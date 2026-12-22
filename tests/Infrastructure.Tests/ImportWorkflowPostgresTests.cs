using System.Data.Common;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using InvestAdvisor.Application.Imports;
using InvestAdvisor.Domain;
using InvestAdvisor.Infrastructure.Imports;
using InvestAdvisor.Infrastructure.Imports.Brokers.Xtb;
using InvestAdvisor.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Testcontainers.PostgreSql;

namespace InvestAdvisor.Infrastructure.Tests;

[CollectionDefinition(nameof(ImportWorkflowPostgresCollection), DisableParallelization = true)]
public sealed class ImportWorkflowPostgresCollection
    : ICollectionFixture<ImportWorkflowPostgresFixture>
{
}

public sealed class ImportWorkflowPostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:19").Build();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await using var dbContext = CreateDbContext();
        await dbContext.Database.MigrateAsync();
    }

    public async Task DisposeAsync() => await _postgres.DisposeAsync();

    public async Task ResetAsync()
    {
        await using var dbContext = CreateDbContext();
        await dbContext.ImportedTransactions.ExecuteDeleteAsync();
        await dbContext.ImportJobs.ExecuteDeleteAsync();
        await dbContext.ImportAccounts.ExecuteDeleteAsync();
        await dbContext.Users.ExecuteDeleteAsync();
    }

    public OwnerDbContext CreateDbContext(params IInterceptor[] interceptors)
    {
        var options = new DbContextOptionsBuilder<OwnerDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .AddInterceptors(interceptors)
            .Options;
        return new OwnerDbContext(options);
    }

    public string CreateConnectionStringForDatabase(string databaseName)
    {
        var connectionString = new NpgsqlConnectionStringBuilder(_postgres.GetConnectionString());
        var adminConnectionString = connectionString.ConnectionString;
        connectionString.Database = databaseName;

        using var connection = new NpgsqlConnection(adminConnectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"CREATE DATABASE \"{databaseName}\"";
        command.ExecuteNonQuery();

        return connectionString.ConnectionString;
    }

    public async Task<(string OwnerId, Guid AccountId)> CreateAccountAsync(
        CancellationToken cancellationToken = default)
    {
        var ownerId = Guid.NewGuid().ToString("N");
        var accountId = Guid.NewGuid();

        await using var dbContext = CreateDbContext();
        dbContext.Users.Add(new OwnerUser
        {
            Id = ownerId,
            UserName = ownerId,
            NormalizedUserName = ownerId.ToUpperInvariant()
        });
        dbContext.ImportAccounts.Add(new ImportAccount
        {
            Id = accountId,
            OwnerUserId = ownerId,
            Name = "Test account",
            Kind = ImportAccountKind.OrdinaryBrokerage,
            BrokerId = Guid.NewGuid(),
            BrokerName = "XTB",
            BaseCurrency = (int)CurrencyCode.PLN,
            IsActive = true
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        return (ownerId, accountId);
    }

}

[Collection(nameof(ImportWorkflowPostgresCollection))]
public sealed class ImportWorkflowPostgresTests(
    ImportWorkflowPostgresFixture fixture)
{
    private static readonly XtbTransactionImporter Importer = new();

    [Fact]
    public async Task Accepts_a_file_at_the_limit_and_rejects_larger_or_unsupported_uploads()
    {
        await fixture.ResetAsync();
        var (ownerId, accountId) = await fixture.CreateAccountAsync();
        var exactLimitFile = new byte[ImportWorkflowService.MaximumFileSizeBytes];
        Array.Fill(exactLimitFile, (byte)' ');
        Encoding.UTF8.GetBytes("ID,Type,Time,Comment,Symbol,Amount\n")
            .CopyTo(exactLimitFile, 0);

        using var exactLimitStream = new MemoryStream(exactLimitFile, writable: false);
        await using (var context = fixture.CreateDbContext())
        {
            var workflow = CreateWorkflow(context);
            var accepted = await workflow.CreateAsync(
                ownerId,
                accountId,
                "xtb.csv",
                exactLimitStream,
                exactLimitFile.Length,
                CancellationToken.None);

            Assert.Equal(ImportJobStatus.Queued, accepted.Status);
            Assert.Equal(
                ImportWorkflowService.MaximumFileSizeBytes,
                await context.ImportJobs
                    .Where(job => job.Id == accepted.Id)
                    .Select(job => job.FileContents!.Length)
                    .SingleAsync());

            await Assert.ThrowsAsync<ImportWorkflowException>(() => workflow.CreateAsync(
                ownerId,
                accountId,
                "too-large.csv",
                Stream.Null,
                (long)ImportWorkflowService.MaximumFileSizeBytes + 1,
                CancellationToken.None));

            await Assert.ThrowsAsync<ImportWorkflowException>(() => workflow.CreateAsync(
                ownerId,
                accountId,
                "unsupported.txt",
                Stream.Null,
                0,
                CancellationToken.None));
        }

        await using var verification = fixture.CreateDbContext();
        Assert.Equal(1, await verification.ImportJobs.CountAsync(job => job.OwnerUserId == ownerId));
    }

    [Fact]
    public async Task Rejects_an_unsupported_export_before_creating_a_job()
    {
        await fixture.ResetAsync();
        var (ownerId, accountId) = await fixture.CreateAccountAsync();
        await using var context = fixture.CreateDbContext();
        var workflow = CreateWorkflow(context);
        using var content = new MemoryStream(Encoding.UTF8.GetBytes("Name,Value\nNot an XTB export,1\n"));

        var exception = await Assert.ThrowsAsync<ImportWorkflowException>(() =>
            workflow.CreateAsync(
                ownerId,
                accountId,
                "unsupported.csv",
                content,
                content.Length,
                CancellationToken.None));

        Assert.Equal("unsupported_file_format", exception.Code);

        using var invalidWorkbook = new MemoryStream(Encoding.UTF8.GetBytes("not an XLSX workbook"));
        var workbookException = await Assert.ThrowsAsync<ImportWorkflowException>(() =>
            workflow.CreateAsync(
                ownerId,
                accountId,
                "unsupported.xlsx",
                invalidWorkbook,
                invalidWorkbook.Length,
                CancellationToken.None));

        Assert.Equal("unsupported_file_format", workbookException.Code);
        Assert.Empty(await context.ImportJobs.ToListAsync());
    }

    [Fact]
    public async Task Import_accounts_and_jobs_are_scoped_to_the_owner()
    {
        await fixture.ResetAsync();
        var (ownerId, accountId) = await fixture.CreateAccountAsync();
        var (otherOwnerId, _) = await fixture.CreateAccountAsync();
        var bytes = await File.ReadAllBytesAsync(FixturePath("xtb_closed_positions_sample.csv"));

        await using (var context = fixture.CreateDbContext())
        {
            using var content = new MemoryStream(bytes, writable: false);
            var exception = await Assert.ThrowsAsync<ImportWorkflowException>(() =>
                CreateWorkflow(context).CreateAsync(
                    otherOwnerId,
                    accountId,
                    "closed.csv",
                    content,
                    bytes.Length,
                    CancellationToken.None));
            Assert.Equal("account_not_found", exception.Code);
        }

        var job = await CreateJobAsync(ownerId, accountId, "closed.csv", bytes);
        await ProcessQueuedJobAsync();

        await using (var context = fixture.CreateDbContext())
        {
            var workflow = CreateWorkflow(context);
            Assert.Null(await workflow.GetAsync(otherOwnerId, job.Id, CancellationToken.None));
            Assert.Null(await workflow.ConfirmAsync(otherOwnerId, job.Id, CancellationToken.None));
            Assert.Null(await workflow.CancelAsync(otherOwnerId, job.Id, CancellationToken.None));
            Assert.Equal(
                ImportJobStatus.AwaitingConfirmation,
                (await workflow.GetAsync(ownerId, job.Id, CancellationToken.None))!.Status);
        }
    }
    [Fact]
    public async Task Applies_new_migrations_to_a_database_created_by_the_legacy_initializer()
    {
        var databaseName = $"legacy_{Guid.NewGuid():N}";
        var connectionString = fixture.CreateConnectionStringForDatabase(databaseName);
        var options = new DbContextOptionsBuilder<OwnerDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var context = new OwnerDbContext(options);
        var initialMigration = context.Database.GetMigrations().First();
        await context.Database.MigrateAsync(initialMigration);
        await context.Database.ExecuteSqlRawAsync("DROP TABLE \"__EFMigrationsHistory\"");

        await DatabaseInitialization.ApplyMigrationsAsync(context, CancellationToken.None);

        Assert.Equal(2, context.Database.GetAppliedMigrations().Count());
        Assert.True(await context.Database.SqlQueryRaw<bool>(
            """SELECT to_regclass('public."import_jobs"') IS NOT NULL AS "Value" """)
            .SingleAsync());
    }

    [Fact]
    public async Task Persists_preview_diagnostics_and_only_imports_after_confirmation()
    {
        await fixture.ResetAsync();
        var (ownerId, accountId) = await fixture.CreateAccountAsync();
        var csv = await AddUnknownOperationAsync("xtb_cash_operations_sample.csv");
        var job = await CreateJobAsync(ownerId, accountId, "cash.csv", csv);

        await using (var context = fixture.CreateDbContext())
        {
            var processor = CreateProcessor(context);
            Assert.True(await processor.ProcessOneAsync(CancellationToken.None));
        }

        await using (var context = fixture.CreateDbContext())
        {
            var preview = await CreateWorkflow(context).GetAsync(ownerId, job.Id, CancellationToken.None);
            Assert.NotNull(preview);
            Assert.Equal(ImportJobStatus.AwaitingConfirmation, preview.Status);
            Assert.Contains(
                "\"status\":\"AwaitingConfirmation\"",
                JsonSerializer.Serialize(
                    preview,
                    new JsonSerializerOptions(JsonSerializerDefaults.Web)));
            Assert.Equal(16, preview.CompletedRows);
            Assert.Equal(16, preview.TotalRows);
            Assert.Equal(15, preview.SupportedTransactionCount);
            Assert.Single(preview.Diagnostics);
            Assert.Equal("900", preview.Diagnostics[0].RecordId);
            Assert.Equal(0, await context.ImportedTransactions.CountAsync(
                transaction => transaction.AccountId == accountId));

            var firstConfirmation = await CreateWorkflow(context)
                .ConfirmAsync(ownerId, job.Id, CancellationToken.None);
            var repeatedConfirmation = await CreateWorkflow(context)
                .ConfirmAsync(ownerId, job.Id, CancellationToken.None);
            Assert.Equal(ImportJobStatus.Committing, firstConfirmation!.Status);
            Assert.Equal(ImportJobStatus.Committing, repeatedConfirmation!.Status);
        }

        await using (var context = fixture.CreateDbContext())
            Assert.True(await CreateProcessor(context).ProcessOneAsync(CancellationToken.None));

        await using (var context = fixture.CreateDbContext())
        {
            var completed = await CreateWorkflow(context).GetAsync(ownerId, job.Id, CancellationToken.None);
            Assert.NotNull(completed);
            Assert.Equal(ImportJobStatus.Completed, completed.Status);
            Assert.Equal(15, completed.SupportedTransactionCount);
            Assert.Single(completed.Diagnostics);
            Assert.Equal(15, await context.ImportedTransactions.CountAsync(
                transaction => transaction.AccountId == accountId));
            Assert.Null(await context.ImportJobs
                .Where(candidate => candidate.Id == job.Id)
                .Select(candidate => candidate.FileContents)
                .SingleAsync());

            var repeatedConfirmation = await CreateWorkflow(context)
                .ConfirmAsync(ownerId, job.Id, CancellationToken.None);
            Assert.Equal(ImportJobStatus.Completed, repeatedConfirmation!.Status);
            Assert.Equal(15, await context.ImportedTransactions.CountAsync(
                transaction => transaction.AccountId == accountId));
        }
    }

    [Fact]
    public async Task Cancellation_before_confirmation_clears_staged_data_without_writing_transactions()
    {
        await fixture.ResetAsync();
        var (ownerId, accountId) = await fixture.CreateAccountAsync();
        await using (var seedContext = fixture.CreateDbContext())
        {
            seedContext.ImportedTransactions.Add(new ImportedTransaction
            {
                Id = Guid.NewGuid(),
                AccountId = accountId,
                Type = "ManualTransaction",
                OperationDateUtc = DateTimeOffset.UtcNow,
                SourceKind = (int)InvestAdvisor.Domain.Transactions.SourceKind.Manual,
                SourceReference = "manual:test",
                SourceObservedAtUtc = DateTimeOffset.UtcNow
            });
            await seedContext.SaveChangesAsync();
        }

        var job = await CreateJobAsync(
            ownerId,
            accountId,
            "closed.csv",
            await File.ReadAllBytesAsync(FixturePath("xtb_closed_positions_sample.csv")));

        await using (var context = fixture.CreateDbContext())
        {
            Assert.True(await CreateProcessor(context).ProcessOneAsync(CancellationToken.None));
            var preview = await CreateWorkflow(context).GetAsync(ownerId, job.Id, CancellationToken.None);
            Assert.NotNull(preview);
            Assert.Equal(8, preview.SupportedTransactionCount);
            Assert.Equal(new DateOnly(2026, 1, 10), preview.EarliestOperationDate);
            Assert.Equal(new DateOnly(2026, 11, 15), preview.LatestOperationDate);
        }

        await using (var context = fixture.CreateDbContext())
        {
            var cancelled = await CreateWorkflow(context)
                .CancelAsync(ownerId, job.Id, CancellationToken.None);
            Assert.Equal(ImportJobStatus.Cancelled, cancelled!.Status);
            Assert.Empty(cancelled.Diagnostics);
            Assert.Null(await context.ImportJobs
                .Where(candidate => candidate.Id == job.Id)
                .Select(candidate => candidate.FileContents)
                .SingleAsync());
        }

        await using var verification = fixture.CreateDbContext();
        Assert.Single(await verification.ImportedTransactions
            .Where(transaction => transaction.AccountId == accountId)
            .ToListAsync());
    }

    [Fact]
    public async Task Cancellation_during_the_uncommitted_write_rolls_back_the_import()
    {
        await fixture.ResetAsync();
        var (ownerId, accountId) = await fixture.CreateAccountAsync();
        var job = await CreateJobAsync(
            ownerId,
            accountId,
            "closed.csv",
            await File.ReadAllBytesAsync(FixturePath("xtb_closed_positions_sample.csv")));
        await ProcessQueuedJobAsync();
        await ConfirmJobAsync(ownerId, job.Id);

        var barrier = new CompletionUpdateBarrier();
        await using var context = fixture.CreateDbContext(barrier);
        var processing = CreateProcessor(context).ProcessOneAsync(CancellationToken.None);
        await barrier.CompletionUpdateStarted.Task.WaitAsync(TimeSpan.FromSeconds(20));

        await using (var cancellationContext = fixture.CreateDbContext())
        {
            var cancellation = await CreateWorkflow(cancellationContext)
                .CancelAsync(ownerId, job.Id, CancellationToken.None);
            Assert.Equal(ImportJobStatus.Committing, cancellation!.Status);
            Assert.True(cancellation.CancellationRequested);
        }

        barrier.AllowCompletionUpdate.TrySetResult();
        Assert.True(await processing);

        await using var verification = fixture.CreateDbContext();
        var finalJob = await CreateWorkflow(verification).GetAsync(
            ownerId,
            job.Id,
            CancellationToken.None);
        Assert.Equal(ImportJobStatus.Cancelled, finalJob!.Status);
        Assert.Empty(await verification.ImportedTransactions
            .Where(transaction => transaction.AccountId == accountId)
            .ToListAsync());
        Assert.Null(await verification.ImportJobs
            .Where(candidate => candidate.Id == job.Id)
            .Select(candidate => candidate.FileContents)
            .SingleAsync());
    }

    [Fact]
    public async Task Database_failure_rolls_back_all_transactions_and_fails_the_job()
    {
        await fixture.ResetAsync();
        var (ownerId, accountId) = await fixture.CreateAccountAsync();
        var job = await CreateJobAsync(
            ownerId,
            accountId,
            "closed.csv",
            await File.ReadAllBytesAsync(FixturePath("xtb_closed_positions_sample.csv")));
        await ProcessQueuedJobAsync();

        await using (var context = fixture.CreateDbContext())
        {
            var storedJob = await context.ImportJobs.SingleAsync(candidate => candidate.Id == job.Id);
            var transactions = JsonNode.Parse(storedJob.TransactionsJson!)!.AsArray();
            transactions[0]!["sourceReference"] = new string('x', 257);
            storedJob.TransactionsJson = transactions.ToJsonString(new JsonSerializerOptions(JsonSerializerDefaults.Web));
            await context.SaveChangesAsync();
        }

        await ConfirmJobAsync(ownerId, job.Id);
        await using (var context = fixture.CreateDbContext())
            Assert.True(await CreateProcessor(context).ProcessOneAsync(CancellationToken.None));

        await using var verification = fixture.CreateDbContext();
        var failed = await CreateWorkflow(verification).GetAsync(ownerId, job.Id, CancellationToken.None);
        Assert.Equal(ImportJobStatus.Failed, failed!.Status);
        Assert.Equal("import_persistence_failed", failed.ErrorCode);
        Assert.Empty(await verification.ImportedTransactions
            .Where(transaction => transaction.AccountId == accountId)
            .ToListAsync());
        Assert.Null(await verification.ImportJobs
            .Where(candidate => candidate.Id == job.Id)
            .Select(candidate => candidate.FileContents)
            .SingleAsync());
    }

    [Fact]
    public async Task Recovers_interrupted_parsing_and_committing_jobs()
    {
        await fixture.ResetAsync();
        var (ownerId, accountId) = await fixture.CreateAccountAsync();
        var job = await CreateJobAsync(
            ownerId,
            accountId,
            "closed.csv",
            await File.ReadAllBytesAsync(FixturePath("xtb_closed_positions_sample.csv")));

        await using (var context = fixture.CreateDbContext())
        {
            await context.ImportJobs
                .Where(candidate => candidate.Id == job.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(
                    candidate => candidate.Status,
                    ImportJobStatus.Parsing));
            await CreateProcessor(context).RecoverInterruptedJobsAsync(CancellationToken.None);
        }

        await using (var context = fixture.CreateDbContext())
        {
            Assert.Equal(ImportJobStatus.Queued, await context.ImportJobs
                .Where(candidate => candidate.Id == job.Id)
                .Select(candidate => candidate.Status)
                .SingleAsync());
            Assert.True(await CreateProcessor(context).ProcessOneAsync(CancellationToken.None));
        }

        await using (var context = fixture.CreateDbContext())
        {
            await context.ImportJobs
                .Where(candidate => candidate.Id == job.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(
                    candidate => candidate.Status,
                    ImportJobStatus.Committing));
        }

        await using (var context = fixture.CreateDbContext())
        {
            await CreateProcessor(context).RecoverInterruptedJobsAsync(CancellationToken.None);
        }

        await using (var context = fixture.CreateDbContext())
        {
            Assert.Equal(ImportJobStatus.Confirmed, await context.ImportJobs
                .Where(candidate => candidate.Id == job.Id)
                .Select(candidate => candidate.Status)
                .SingleAsync());
        }
    }

    [Fact]
    public async Task Expires_unconfirmed_previews_and_clears_staged_and_normalized_data()
    {
        await fixture.ResetAsync();
        var (ownerId, accountId) = await fixture.CreateAccountAsync();
        var timeProvider = new MutableTimeProvider(DateTimeOffset.UtcNow);
        var job = await CreateJobAsync(
            ownerId,
            accountId,
            "closed.csv",
            await File.ReadAllBytesAsync(FixturePath("xtb_closed_positions_sample.csv")),
            timeProvider);

        await using (var context = fixture.CreateDbContext())
            Assert.True(await CreateProcessor(context, timeProvider).ProcessOneAsync(CancellationToken.None));

        timeProvider.Advance(TimeSpan.FromHours(24).Add(TimeSpan.FromSeconds(1)));
        await using (var context = fixture.CreateDbContext())
            Assert.False(await CreateProcessor(context, timeProvider).ProcessOneAsync(CancellationToken.None));

        await using var verification = fixture.CreateDbContext();
        var expired = await CreateWorkflow(verification, timeProvider)
            .GetAsync(ownerId, job.Id, CancellationToken.None);
        Assert.Equal(ImportJobStatus.Expired, expired!.Status);
        Assert.Null(await verification.ImportJobs
            .Where(candidate => candidate.Id == job.Id)
            .Select(candidate => candidate.FileContents)
            .SingleAsync());
        Assert.Null(await verification.ImportJobs
            .Where(candidate => candidate.Id == job.Id)
            .Select(candidate => candidate.TransactionsJson)
            .SingleAsync());
    }

    private async Task<ImportJobView> CreateJobAsync(
        string ownerId,
        Guid accountId,
        string fileName,
        byte[] bytes,
        TimeProvider? timeProvider = null)
    {
        await using var context = fixture.CreateDbContext();
        using var content = new MemoryStream(bytes, writable: false);
        return await CreateWorkflow(context, timeProvider).CreateAsync(
            ownerId,
            accountId,
            fileName,
            content,
            bytes.Length,
            CancellationToken.None);
    }

    private async Task ProcessQueuedJobAsync()
    {
        await using var context = fixture.CreateDbContext();
        Assert.True(await CreateProcessor(context).ProcessOneAsync(CancellationToken.None));
    }

    private async Task ConfirmJobAsync(string ownerId, Guid jobId)
    {
        await using var context = fixture.CreateDbContext();
        var confirmed = await CreateWorkflow(context).ConfirmAsync(ownerId, jobId, CancellationToken.None);
        Assert.Equal(ImportJobStatus.Committing, confirmed!.Status);
    }

    private static ImportWorkflowService CreateWorkflow(
        OwnerDbContext dbContext,
        TimeProvider? timeProvider = null) =>
        new(dbContext, Importer, timeProvider ?? TimeProvider.System);

    private static ImportJobProcessor CreateProcessor(
        OwnerDbContext dbContext,
        TimeProvider? timeProvider = null) =>
        new(
            dbContext,
            Importer,
            timeProvider ?? TimeProvider.System,
            NullLogger<ImportJobProcessor>.Instance);

    private static async Task<byte[]> AddUnknownOperationAsync(string fileName)
    {
        var original = await File.ReadAllTextAsync(FixturePath(fileName));
        return Encoding.UTF8.GetBytes(
            $"{original.TrimEnd()}\r\n900,Rebate,10.01.2026 09:15:22,Unknown operation,,5.0\r\n");
    }

    private static string FixturePath(string fileName) =>
        Path.Combine(AppContext.BaseDirectory, "TestData", "XTB", fileName);

    private sealed class MutableTimeProvider(DateTimeOffset currentTime) : TimeProvider
    {
        private DateTimeOffset _currentTime = currentTime;

        public override DateTimeOffset GetUtcNow() => _currentTime;

        public void Advance(TimeSpan amount) => _currentTime = _currentTime.Add(amount);
    }

    private sealed class CompletionUpdateBarrier : DbCommandInterceptor
    {
        public TaskCompletionSource CompletionUpdateStarted { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource AllowCompletionUpdate { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            var completingJob = command.CommandText.Contains(
                    "\"Status\" = 'Completed'",
                    StringComparison.Ordinal)
                || command.Parameters.Cast<DbParameter>().Any(parameter =>
                    string.Equals(parameter.Value?.ToString(), "Completed", StringComparison.Ordinal));
            if (completingJob)
            {
                CompletionUpdateStarted.TrySetResult();
                await AllowCompletionUpdate.Task.WaitAsync(cancellationToken);
            }

            return result;
        }
    }
}
