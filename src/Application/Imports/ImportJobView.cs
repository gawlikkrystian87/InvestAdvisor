namespace InvestAdvisor.Application.Imports;

public sealed record ImportJobView(
    Guid Id,
    ImportJobStatus Status,
    bool CancellationRequested,
    int CompletedRows,
    int? TotalRows,
    int? SupportedTransactionCount,
    DateOnly? EarliestOperationDate,
    DateOnly? LatestOperationDate,
    IReadOnlyList<ImportDiagnosticView> Diagnostics,
    string? ErrorCode);

public sealed record ImportDiagnosticView(
    int RowNumber,
    string? RecordId,
    string Kind,
    string Reason);
