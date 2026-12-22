using System.Collections.ObjectModel;
using InvestAdvisor.Domain.Transactions;

namespace InvestAdvisor.Infrastructure.Imports.Brokers.Xtb;

public enum XtbExportKind
{
    ClosedPositions,
    OpenPositions,
    CashOperations
}

public enum XtbFileFormat
{
    Csv,
    Xlsx
}

public sealed record XtbDetectedFormat(XtbFileFormat FileFormat, XtbExportKind ExportKind);

public enum XtbDiagnosticKind
{
    MalformedRow,
    UnknownOperation
}

public sealed record XtbImportDiagnostic(
    int RowNumber,
    string? RecordId,
    XtbDiagnosticKind Kind,
    string Reason);

public sealed class XtbSourceRow
{
    public XtbSourceRow(
        int rowNumber,
        string? recordId,
        IReadOnlyDictionary<string, string> values)
    {
        RowNumber = rowNumber;
        RecordId = recordId;
        Values = new ReadOnlyDictionary<string, string>(
            values.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase));
    }

    public int RowNumber { get; }

    public string? RecordId { get; }

    public IReadOnlyDictionary<string, string> Values { get; }
}

public sealed class XtbImportResult
{
    public XtbImportResult(
        XtbFileFormat fileFormat,
        XtbExportKind exportKind,
        IReadOnlyList<Transaction> transactions,
        IReadOnlyList<XtbImportDiagnostic> diagnostics,
        IReadOnlyList<XtbSourceRow> sourceRows)
    {
        FileFormat = fileFormat;
        ExportKind = exportKind;
        Transactions = Array.AsReadOnly(transactions.ToArray());
        Diagnostics = Array.AsReadOnly(diagnostics.ToArray());
        SourceRows = Array.AsReadOnly(sourceRows.ToArray());
    }

    public XtbFileFormat FileFormat { get; }

    public XtbExportKind ExportKind { get; }

    public IReadOnlyList<Transaction> Transactions { get; }

    public IReadOnlyList<XtbImportDiagnostic> Diagnostics { get; }

    public IReadOnlyList<XtbSourceRow> SourceRows { get; }
}
