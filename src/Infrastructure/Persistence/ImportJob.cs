using InvestAdvisor.Application.Imports;

namespace InvestAdvisor.Infrastructure.Persistence;

public sealed class ImportJob
{
    public Guid Id { get; set; }

    public required string OwnerUserId { get; set; }

    public Guid AccountId { get; set; }

    public required string FileExtension { get; set; }

    public byte[]? FileContents { get; set; }

    public ImportJobStatus Status { get; set; }

    public bool CancellationRequested { get; set; }

    public int CompletedRows { get; set; }

    public int? TotalRows { get; set; }

    public int? SupportedTransactionCount { get; set; }

    public DateOnly? EarliestOperationDate { get; set; }

    public DateOnly? LatestOperationDate { get; set; }

    public string? TransactionsJson { get; set; }

    public string? DiagnosticsJson { get; set; }

    public string? ErrorCode { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? PreviewExpiresAtUtc { get; set; }
}
