using System.Net;
using System.Text.Json;
using Microsoft.VisualBasic.FileIO;
using InvestAdvisor.Application.Imports;
using InvestAdvisor.Domain;
using InvestAdvisor.Domain.Instruments;
using InvestAdvisor.Domain.Transactions;
using InvestAdvisor.Infrastructure.Imports.Brokers.Xtb;
using InvestAdvisor.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InvestAdvisor.Infrastructure.Imports;

public sealed class ImportWorkflowService(
    OwnerDbContext dbContext,
    XtbTransactionImporter importer,
    TimeProvider timeProvider) : IImportWorkflow
{
    public const int MaximumFileSizeBytes = 25 * 1024 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<ImportJobView> CreateAsync(
        string ownerId,
        Guid accountId,
        string fileName,
        Stream content,
        long contentLength,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(content);

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (extension is not ".csv" and not ".xlsx")
        {
            throw new ImportWorkflowException(
                "unsupported_file_type",
                "Obsługiwane są wyłącznie pliki CSV i XLSX eksportowane z XTB.",
                (int)HttpStatusCode.UnsupportedMediaType);
        }

        if (contentLength < 0 || contentLength > MaximumFileSizeBytes)
        {
            throw new ImportWorkflowException(
                "file_too_large",
                "Plik nie może być większy niż 25 MiB.",
                (int)HttpStatusCode.RequestEntityTooLarge);
        }

        var account = await dbContext.ImportAccounts
            .AsNoTracking()
            .SingleOrDefaultAsync(
                candidate => candidate.Id == accountId
                    && candidate.OwnerUserId == ownerId
                    && candidate.IsActive,
                cancellationToken);
        if (account is null)
        {
            throw new ImportWorkflowException(
                "account_not_found",
                "Wybrane konto jest niedostępne.",
                (int)HttpStatusCode.NotFound);
        }

        if (!string.Equals(account.BrokerName, "XTB", StringComparison.OrdinalIgnoreCase))
        {
            throw new ImportWorkflowException(
                "unsupported_account_broker",
                "Ten przepływ importu obsługuje wyłącznie konta XTB.",
                (int)HttpStatusCode.UnprocessableEntity);
        }

        var bytes = await ReadBoundedAsync(content, contentLength, cancellationToken);
        try
        {
            using var validationInput = new MemoryStream(bytes, writable: false);
            importer.Detect(validationInput, $"xtb{extension}");
        }
        catch (NotSupportedException)
        {
            throw new ImportWorkflowException(
                "unsupported_file_format",
                "Plik nie jest obsługiwanym eksportem XTB.",
                (int)HttpStatusCode.UnsupportedMediaType);
        }
        catch (InvalidDataException)
        {
            throw new ImportWorkflowException(
                "unsupported_file_format",
                "Plik nie jest obsługiwanym eksportem XTB.",
                (int)HttpStatusCode.UnsupportedMediaType);
        }
        catch (MalformedLineException)
        {
            throw new ImportWorkflowException(
                "unsupported_file_format",
                "Plik nie jest obsługiwanym eksportem XTB.",
                (int)HttpStatusCode.UnsupportedMediaType);
        }
        catch (System.IO.FileFormatException)
        {
            throw new ImportWorkflowException(
                "unsupported_file_format",
                "Plik nie jest obsługiwanym eksportem XTB.",
                (int)HttpStatusCode.UnsupportedMediaType);
        }

        var job = new ImportJob
        {
            Id = Guid.NewGuid(),
            OwnerUserId = ownerId,
            AccountId = accountId,
            FileExtension = extension,
            FileContents = bytes,
            Status = ImportJobStatus.Queued,
            CreatedAtUtc = timeProvider.GetUtcNow()
        };

        dbContext.ImportJobs.Add(job);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToView(job);
    }

    public async Task<ImportJobView?> GetAsync(
        string ownerId,
        Guid jobId,
        CancellationToken cancellationToken)
    {
        var job = await FindOwnedJobAsync(ownerId, jobId, cancellationToken);
        return job is null ? null : ToView(job);
    }

    public async Task<ImportJobView?> ConfirmAsync(
        string ownerId,
        Guid jobId,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        await dbContext.ImportJobs
            .Where(job => job.Id == jobId
                && job.OwnerUserId == ownerId
                && job.Status == ImportJobStatus.AwaitingConfirmation
                && job.PreviewExpiresAtUtc <= now)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(job => job.Status, ImportJobStatus.Expired)
                    .SetProperty(job => job.FileContents, (byte[]?)null)
                    .SetProperty(job => job.TransactionsJson, (string?)null)
                    .SetProperty(job => job.DiagnosticsJson, (string?)null)
                    .SetProperty(job => job.SupportedTransactionCount, (int?)null)
                    .SetProperty(job => job.EarliestOperationDate, (DateOnly?)null)
                    .SetProperty(job => job.LatestOperationDate, (DateOnly?)null),
                cancellationToken);

        await dbContext.ImportJobs
            .Where(job => job.Id == jobId
                && job.OwnerUserId == ownerId
                && job.Status == ImportJobStatus.AwaitingConfirmation
                && job.PreviewExpiresAtUtc > now)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(job => job.Status, ImportJobStatus.Confirmed),
                cancellationToken);

        var job = await FindOwnedJobAsync(ownerId, jobId, cancellationToken);
        if (job is null)
            return null;

        if (job.Status is ImportJobStatus.Confirmed
            or ImportJobStatus.Committing
            or ImportJobStatus.Completed
            or ImportJobStatus.Expired)
        {
            return ToView(job);
        }

        throw InvalidState("Nie można zatwierdzić importu w jego bieżącym stanie.");
    }

    public async Task<ImportJobView?> CancelAsync(
        string ownerId,
        Guid jobId,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var job = await FindOwnedJobAsync(ownerId, jobId, cancellationToken);
            if (job is null)
                return null;

            if (job.Status is ImportJobStatus.Queued
                or ImportJobStatus.AwaitingConfirmation
                or ImportJobStatus.Confirmed)
            {
                var cancelled = await dbContext.ImportJobs
                    .Where(candidate => candidate.Id == jobId
                        && candidate.OwnerUserId == ownerId
                        && candidate.Status == job.Status)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(candidate => candidate.Status, ImportJobStatus.Cancelled)
                            .SetProperty(candidate => candidate.FileContents, (byte[]?)null)
                            .SetProperty(candidate => candidate.TransactionsJson, (string?)null)
                            .SetProperty(candidate => candidate.DiagnosticsJson, (string?)null)
                            .SetProperty(candidate => candidate.SupportedTransactionCount, (int?)null)
                            .SetProperty(candidate => candidate.EarliestOperationDate, (DateOnly?)null)
                            .SetProperty(candidate => candidate.LatestOperationDate, (DateOnly?)null)
                            .SetProperty(candidate => candidate.CancellationRequested, false),
                        cancellationToken);
                if (cancelled > 0)
                    return await GetAsync(ownerId, jobId, cancellationToken);
            }
            else if (job.Status is ImportJobStatus.Parsing or ImportJobStatus.Committing)
            {
                var requested = await dbContext.ImportJobs
                    .Where(candidate => candidate.Id == jobId
                        && candidate.OwnerUserId == ownerId
                        && candidate.Status == job.Status)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            candidate => candidate.CancellationRequested,
                            true),
                        cancellationToken);
                if (requested > 0)
                    return await GetAsync(ownerId, jobId, cancellationToken);
            }
            else if (job.Status is ImportJobStatus.Completed
                or ImportJobStatus.Cancelled
                or ImportJobStatus.Failed
                or ImportJobStatus.Expired)
            {
                return ToView(job);
            }
            else
            {
                throw new InvalidOperationException("The import job has an unknown state.");
            }
        }

        throw new InvalidOperationException("The import job changed repeatedly while cancellation was requested.");
    }

    internal static ImportedTransaction ToRecord(Transaction transaction, Guid jobId)
    {
        var record = new ImportedTransaction
        {
            Id = transaction.Id.Value,
            AccountId = transaction.Account.Id.Value,
            ImportJobId = jobId,
            Type = transaction.GetType().Name,
            OperationDateUtc = transaction.OperationDate.ToUniversalTime(),
            OperationOffsetMinutes = checked((short)transaction.OperationDate.Offset.TotalMinutes),
            SourceKind = (int)transaction.Source.Kind,
            SourceReference = transaction.Source.Reference,
            SourceObservedAtUtc = transaction.Source.ObservedAt.ToUniversalTime()
        };

        switch (transaction)
        {
            case PurchaseTransaction purchase:
                SetInstrument(record, purchase.Instrument);
                record.Quantity = purchase.Quantity;
                record.UnitPrice = purchase.UnitPrice;
                record.Fee = purchase.Fee;
                break;
            case SaleTransaction sale:
                SetInstrument(record, sale.Instrument);
                record.Quantity = sale.Quantity;
                record.UnitPrice = sale.UnitPrice;
                record.Fee = sale.Fee;
                break;
            case DividendTransaction dividend:
                SetInstrument(record, dividend.Instrument);
                record.Amount = dividend.Amount;
                record.Currency = (int)dividend.Currency;
                break;
            case ContributionTransaction contribution:
                record.Amount = contribution.Amount;
                record.Currency = (int)contribution.Currency;
                break;
            case WithdrawalTransaction withdrawal:
                record.Amount = withdrawal.Amount;
                record.Currency = (int)withdrawal.Currency;
                break;
            case FeeTransaction fee:
                record.Amount = fee.Amount;
                record.Currency = (int)fee.Currency;
                break;
            case InterestTransaction interest:
                record.Amount = interest.Amount;
                record.Currency = (int)interest.Currency;
                break;
            case CurrencyExchangeTransaction exchange:
                record.SourceCurrency = (int)exchange.SourceCurrency;
                record.SourceAmount = exchange.SourceAmount;
                record.TargetCurrency = (int)exchange.TargetCurrency;
                record.TargetAmount = exchange.TargetAmount;
                break;
            default:
                throw new InvalidOperationException("The transaction type is not supported for persistence.");
        }

        return record;
    }

    internal static string SerializeTransactions(IEnumerable<Transaction> transactions, Guid jobId) =>
        JsonSerializer.Serialize(
            transactions.Select(transaction => ToRecord(transaction, jobId)).ToArray(),
            JsonOptions);

    internal static IReadOnlyList<ImportedTransaction> DeserializeTransactions(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new InvalidOperationException("The import preview is missing its normalized transactions.");

        return JsonSerializer.Deserialize<ImportedTransaction[]>(json, JsonOptions)
            ?? throw new InvalidOperationException("The import preview contains invalid transaction data.");
    }

    internal static string SerializeDiagnostics(IEnumerable<XtbImportDiagnostic> diagnostics) =>
        JsonSerializer.Serialize(
            diagnostics.Select(diagnostic => new ImportDiagnosticView(
                diagnostic.RowNumber,
                diagnostic.RecordId,
                diagnostic.Kind.ToString(),
                diagnostic.Reason)).ToArray(),
            JsonOptions);

    internal static void CancelAndClear(ImportJob job)
    {
        job.Status = ImportJobStatus.Cancelled;
        job.FileContents = null;
        job.TransactionsJson = null;
        job.DiagnosticsJson = null;
        job.SupportedTransactionCount = null;
        job.EarliestOperationDate = null;
        job.LatestOperationDate = null;
        job.CancellationRequested = false;
    }

    internal static ImportJobView ToView(ImportJob job) =>
        new(
            job.Id,
            job.Status == ImportJobStatus.Confirmed ? ImportJobStatus.Committing : job.Status,
            job.CancellationRequested,
            job.CompletedRows,
            job.TotalRows,
            job.SupportedTransactionCount,
            job.EarliestOperationDate,
            job.LatestOperationDate,
            DeserializeDiagnostics(job.DiagnosticsJson),
            job.ErrorCode);

    internal static IReadOnlyList<ImportDiagnosticView> DeserializeDiagnostics(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];

        return JsonSerializer.Deserialize<ImportDiagnosticView[]>(json, JsonOptions)
            ?? throw new InvalidOperationException("The import preview contains invalid diagnostic data.");
    }

    internal static ImportWorkflowException InvalidState(string message) =>
        new("invalid_import_state", message, (int)HttpStatusCode.Conflict);

    private async Task<ImportJob?> FindOwnedJobAsync(
        string ownerId,
        Guid jobId,
        CancellationToken cancellationToken) =>
        await dbContext.ImportJobs.AsNoTracking().SingleOrDefaultAsync(
            job => job.Id == jobId && job.OwnerUserId == ownerId,
            cancellationToken);

    private static void SetInstrument(ImportedTransaction record, Instrument instrument)
    {
        record.InstrumentId = instrument.Id.Value;
        record.InstrumentType = (int)instrument.Type;
        record.InstrumentCurrency = (int)instrument.Currency;
        record.InstrumentName = instrument.Name;
        record.InstrumentTicker = instrument.Ticker;
    }

    private static async Task<byte[]> ReadBoundedAsync(
        Stream content,
        long expectedLength,
        CancellationToken cancellationToken)
    {
        await using var buffer = new MemoryStream((int)expectedLength);
        var chunk = new byte[81920];
        while (true)
        {
            var read = await content.ReadAsync(chunk, cancellationToken);
            if (read == 0)
                break;

            if (buffer.Length + read > MaximumFileSizeBytes)
            {
                throw new ImportWorkflowException(
                    "file_too_large",
                    "Plik nie może być większy niż 25 MiB.",
                    (int)HttpStatusCode.RequestEntityTooLarge);
            }

            await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
        }

        if (buffer.Length == 0)
        {
            throw new ImportWorkflowException(
                "empty_file",
                "Wybrany plik jest pusty.",
                (int)HttpStatusCode.BadRequest);
        }

        if (buffer.Length != expectedLength)
        {
            throw new ImportWorkflowException(
                "invalid_upload",
                "Rozmiar przesłanego pliku jest niezgodny z żądaniem.",
                (int)HttpStatusCode.BadRequest);
        }

        return buffer.ToArray();
    }
}
