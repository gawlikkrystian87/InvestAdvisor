using InvestAdvisor.Application.Imports;
using InvestAdvisor.Domain.Accounts;
using InvestAdvisor.Domain.Transactions;
using InvestAdvisor.Infrastructure.Imports.Brokers.Xtb;
using InvestAdvisor.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InvestAdvisor.Infrastructure.Imports;

public sealed class ImportJobProcessor(
    OwnerDbContext dbContext,
    XtbTransactionImporter importer,
    TimeProvider timeProvider,
    ILogger<ImportJobProcessor> logger)
{
    public async Task RecoverInterruptedJobsAsync(CancellationToken cancellationToken)
    {
        var jobs = await dbContext.ImportJobs
            .Where(job => job.Status == ImportJobStatus.Parsing
                || job.Status == ImportJobStatus.Committing
                || job.CancellationRequested)
            .ToListAsync(cancellationToken);

        foreach (var job in jobs)
        {
            if (job.CancellationRequested)
            {
                ImportWorkflowService.CancelAndClear(job);
            }
            else if (job.Status == ImportJobStatus.Parsing)
            {
                job.Status = ImportJobStatus.Queued;
                job.CompletedRows = 0;
                job.TotalRows = null;
            }
            else if (job.Status == ImportJobStatus.Committing
                && !string.IsNullOrWhiteSpace(job.TransactionsJson))
            {
                job.Status = ImportJobStatus.Confirmed;
            }
            else
            {
                FailAndClear(job, "import_recovery_failed");
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ProcessOneAsync(CancellationToken cancellationToken)
    {
        await ExpirePreviewsAsync(cancellationToken);
        if (await ProcessQueuedJobAsync(cancellationToken))
            return true;

        return await ProcessConfirmedJobAsync(cancellationToken);
    }

    private async Task<bool> ProcessQueuedJobAsync(CancellationToken cancellationToken)
    {
        var jobId = await dbContext.ImportJobs
            .Where(job => job.Status == ImportJobStatus.Queued)
            .OrderBy(job => job.CreatedAtUtc)
            .Select(job => (Guid?)job.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (jobId is null)
            return false;

        var claimed = await dbContext.ImportJobs
            .Where(job => job.Id == jobId && job.Status == ImportJobStatus.Queued)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(job => job.Status, ImportJobStatus.Parsing)
                    .SetProperty(job => job.CompletedRows, 0)
                    .SetProperty(job => job.TotalRows, (int?)null),
                cancellationToken);
        if (claimed == 0)
            return true;

        try
        {
            var job = await dbContext.ImportJobs.SingleAsync(
                candidate => candidate.Id == jobId,
                cancellationToken);
            if (job.CancellationRequested)
            {
                ImportWorkflowService.CancelAndClear(job);
                await dbContext.SaveChangesAsync(cancellationToken);
                return true;
            }

            var account = await dbContext.ImportAccounts
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    candidate => candidate.Id == job.AccountId
                        && candidate.OwnerUserId == job.OwnerUserId
                        && candidate.IsActive,
                    cancellationToken);
            if (account is null || job.FileContents is null)
            {
                FailAndClear(job, account is null ? "account_unavailable" : "source_file_unavailable");
                await dbContext.SaveChangesAsync(cancellationToken);
                return true;
            }

            using var input = new MemoryStream(job.FileContents, writable: false);
            var result = importer.Import(input, $"xtb{job.FileExtension}", ImportAccountMapper.ToDomain(account));
            var rows = result.SourceRows
                .Select(row => row.RowNumber)
                .Concat(result.Diagnostics.Select(diagnostic => diagnostic.RowNumber))
                .Distinct()
                .Count();

            job.CompletedRows = rows;
            job.TotalRows = rows;
            job.SupportedTransactionCount = result.Transactions.Count;
            job.EarliestOperationDate = result.Transactions.Count == 0
                ? null
                : DateOnly.FromDateTime(result.Transactions.Min(transaction => transaction.OperationDate).Date);
            job.LatestOperationDate = result.Transactions.Count == 0
                ? null
                : DateOnly.FromDateTime(result.Transactions.Max(transaction => transaction.OperationDate).Date);
            job.TransactionsJson = ImportWorkflowService.SerializeTransactions(result.Transactions, job.Id);
            job.DiagnosticsJson = ImportWorkflowService.SerializeDiagnostics(result.Diagnostics);
            job.PreviewExpiresAtUtc = timeProvider.GetUtcNow().AddHours(24);
            await dbContext.SaveChangesAsync(cancellationToken);

            var previewCreated = await dbContext.ImportJobs
                .Where(candidate => candidate.Id == job.Id
                    && candidate.Status == ImportJobStatus.Parsing
                    && !candidate.CancellationRequested)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        candidate => candidate.Status,
                        ImportJobStatus.AwaitingConfirmation),
                    cancellationToken);
            if (previewCreated == 0)
                await MarkCancelledAsync(job.Id, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(
                "Import job {ImportJobId} failed during parsing ({ExceptionType}).",
                jobId,
                exception.GetType().Name);
            await MarkFailedAsync(jobId.Value, "import_processing_failed", cancellationToken);
        }

        return true;
    }

    private async Task<bool> ProcessConfirmedJobAsync(CancellationToken cancellationToken)
    {
        var jobId = await dbContext.ImportJobs
            .Where(job => job.Status == ImportJobStatus.Confirmed)
            .OrderBy(job => job.CreatedAtUtc)
            .Select(job => (Guid?)job.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (jobId is null)
            return false;

        var claimed = await dbContext.ImportJobs
            .Where(job => job.Id == jobId && job.Status == ImportJobStatus.Confirmed)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(job => job.Status, ImportJobStatus.Committing),
                cancellationToken);
        if (claimed == 0)
            return true;

        try
        {
            if (!await CommitImportAsync(jobId.Value, cancellationToken))
                await MarkCancelledAsync(jobId.Value, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(
                "Import job {ImportJobId} failed during persistence ({ExceptionType}).",
                jobId,
                exception.GetType().Name);
            await MarkFailedAsync(jobId.Value, "import_persistence_failed", cancellationToken);
        }

        return true;
    }

    private async Task<bool> CommitImportAsync(Guid jobId, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var job = await dbContext.ImportJobs
            .AsNoTracking()
            .SingleAsync(candidate => candidate.Id == jobId, cancellationToken);
        if (job.CancellationRequested)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        var accountExists = await dbContext.ImportAccounts.AnyAsync(
            account => account.Id == job.AccountId
                && account.OwnerUserId == job.OwnerUserId
                && account.IsActive,
            cancellationToken);
        if (!accountExists)
            throw new InvalidOperationException("The import account is no longer available.");

        var transactions = ImportWorkflowService.DeserializeTransactions(job.TransactionsJson);
        dbContext.ImportedTransactions.AddRange(transactions);
        await dbContext.SaveChangesAsync(cancellationToken);

        var completed = await dbContext.ImportJobs
            .Where(candidate => candidate.Id == jobId
                && candidate.Status == ImportJobStatus.Committing
                && !candidate.CancellationRequested)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(candidate => candidate.Status, ImportJobStatus.Completed)
                    .SetProperty(candidate => candidate.FileContents, (byte[]?)null)
                    .SetProperty(candidate => candidate.TransactionsJson, (string?)null),
                cancellationToken);
        if (completed == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private async Task ExpirePreviewsAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        await dbContext.ImportJobs
            .Where(job => job.Status == ImportJobStatus.AwaitingConfirmation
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
    }

    private async Task MarkCancelledAsync(Guid jobId, CancellationToken cancellationToken)
    {
        await dbContext.ImportJobs
            .Where(candidate => candidate.Id == jobId
                && candidate.Status != ImportJobStatus.Completed
                && candidate.Status != ImportJobStatus.Cancelled)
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
    }

    private async Task MarkFailedAsync(
        Guid jobId,
        string errorCode,
        CancellationToken cancellationToken)
    {
        await dbContext.ImportJobs
            .Where(candidate => candidate.Id == jobId
                && candidate.Status != ImportJobStatus.Completed
                && candidate.Status != ImportJobStatus.Cancelled)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(candidate => candidate.Status, ImportJobStatus.Failed)
                    .SetProperty(candidate => candidate.ErrorCode, errorCode)
                    .SetProperty(candidate => candidate.FileContents, (byte[]?)null)
                    .SetProperty(candidate => candidate.TransactionsJson, (string?)null)
                    .SetProperty(candidate => candidate.DiagnosticsJson, (string?)null)
                    .SetProperty(candidate => candidate.SupportedTransactionCount, (int?)null)
                    .SetProperty(candidate => candidate.EarliestOperationDate, (DateOnly?)null)
                    .SetProperty(candidate => candidate.LatestOperationDate, (DateOnly?)null)
                    .SetProperty(candidate => candidate.CancellationRequested, false),
                cancellationToken);
    }

    private static void FailAndClear(ImportJob job, string errorCode)
    {
        job.Status = ImportJobStatus.Failed;
        job.ErrorCode = errorCode;
        job.FileContents = null;
        job.TransactionsJson = null;
        job.DiagnosticsJson = null;
        job.SupportedTransactionCount = null;
        job.EarliestOperationDate = null;
        job.LatestOperationDate = null;
        job.CancellationRequested = false;
    }
}
