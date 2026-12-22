using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using InvestAdvisor.Domain;
using InvestAdvisor.Domain.Accounts;
using InvestAdvisor.Domain.Instruments;
using InvestAdvisor.Domain.Transactions;
using Microsoft.VisualBasic.FileIO;

namespace InvestAdvisor.Infrastructure.Imports.Brokers.Xtb;

public sealed class XtbTransactionImporter
{
    private const string XtbDateFormat = "dd.MM.yyyy HH:mm:ss";
    private static readonly TimeZoneInfo WarsawTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");
    private static readonly Regex TradeCommentPattern = new(
        @"^(?<action>OPEN|CLOSE)\s+(?<side>BUY|SELL)\s+(?<quantity>\d+(?:\.\d+)?)\s*@\s*(?<price>\d+(?:\.\d+)?)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly string[] ClosedPositionHeaders =
    [
        "Position", "Symbol", "Type", "Volume", "Open time", "Open price",
        "Close time", "Close price", "Purchase value", "Sale value",
        "Commission", "Swap", "Rollover", "Gross P/L", "Net P/L", "Comment"
    ];

    private static readonly string[] OpenPositionHeaders =
    [
        "Position", "Symbol", "Type", "Volume", "Open time", "Open price",
        "Market price", "Purchase value", "Commission", "Swap", "Rollover",
        "Gross P/L", "Net P/L", "Comment"
    ];

    private static readonly string[] CashOperationHeaders =
    [
        "ID", "Type", "Time", "Comment", "Symbol", "Amount"
    ];

    public XtbDetectedFormat Detect(Stream input, string fileName)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        EnsureReadable(input);

        using var buffer = BufferInput(input);
        return DetectBuffered(buffer, fileName);
    }

    public XtbImportResult Import(Stream input, string fileName, Account account)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(account);
        EnsureReadable(input);

        using var buffer = BufferInput(input);
        var format = DetectBuffered(buffer, fileName);
        var exportKind = format.ExportKind;
        var sourceReference = CreateSourceReference(buffer, exportKind);
        var transactions = new List<Transaction>();
        var diagnostics = new List<XtbImportDiagnostic>();
        var sourceRows = new List<XtbSourceRow>();

        if (format.FileFormat == XtbFileFormat.Csv)
        {
            ParseCsv(
                buffer,
                exportKind,
                account,
                sourceReference,
                transactions,
                diagnostics,
                sourceRows);
        }
        else
        {
            ParseWorkbook(
                buffer,
                exportKind,
                account,
                sourceReference,
                transactions,
                diagnostics,
                sourceRows);
        }

        return new XtbImportResult(format.FileFormat, exportKind, transactions, diagnostics, sourceRows);
    }

    private static XtbDetectedFormat DetectBuffered(Stream input, string fileName)
    {
        input.Position = 0;
        var extension = Path.GetExtension(fileName);

        if (extension.Equals(".csv", StringComparison.OrdinalIgnoreCase))
            return new XtbDetectedFormat(XtbFileFormat.Csv, DetectCsv(input));

        if (extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            return new XtbDetectedFormat(XtbFileFormat.Xlsx, DetectWorkbook(input));

        throw new NotSupportedException("Only XTB CSV and XLSX files are supported.");
    }

    private static XtbExportKind DetectCsv(Stream input)
    {
        using var reader = new StreamReader(input, Encoding.UTF8, true, 1024, leaveOpen: true);
        using var parser = CreateCsvParser(reader);

        while (!parser.EndOfData)
        {
            var fields = parser.ReadFields();
            if (fields is null || IsBlank(fields))
                continue;

            if (TryCreateHeader(fields, out var exportKind, out _))
                return exportKind;

            throw new NotSupportedException("The CSV header is not a supported XTB export layout.");
        }

        throw new NotSupportedException("The CSV file does not contain an XTB header.");
    }

    private static XtbExportKind DetectWorkbook(Stream input)
    {
        input.Position = 0;
        using var workbook = new XLWorkbook(input);
        var matches = FindWorkbookHeaders(workbook);

        return matches.Count switch
        {
            1 => matches[0].ExportKind,
            0 => throw new NotSupportedException("The workbook does not contain a supported XTB worksheet."),
            _ => throw new NotSupportedException("The workbook contains multiple XTB data worksheets.")
        };
    }

    private static void ParseCsv(
        Stream input,
        XtbExportKind exportKind,
        Account account,
        string sourceReference,
        List<Transaction> transactions,
        List<XtbImportDiagnostic> diagnostics,
        List<XtbSourceRow> sourceRows)
    {
        input.Position = 0;
        using var reader = new StreamReader(input, Encoding.UTF8, true, 1024, leaveOpen: true);
        using var parser = CreateCsvParser(reader);

        XtbTableHeader? header = null;
        var recordNumber = 0;
        while (!parser.EndOfData)
        {
            string[]? fields;
            try
            {
                fields = parser.ReadFields();
            }
            catch (MalformedLineException)
            {
                recordNumber++;
                AddMalformed(
                    diagnostics,
                    recordNumber,
                    null,
                    "CSV record contains invalid quoting.");
                continue;
            }

            recordNumber++;
            if (fields is null || IsBlank(fields))
                continue;

            if (header is null)
            {
                if (!TryCreateHeader(fields, out var detectedKind, out header)
                    || detectedKind != exportKind)
                {
                    throw new NotSupportedException("The CSV header changed after format detection.");
                }

                continue;
            }

            var values = CreateRowValues(header, fields);
            var recordId = GetRecordId(values, exportKind);
            sourceRows.Add(new XtbSourceRow(recordNumber, recordId, values));

            if (fields.Length != header.FieldCount)
            {
                AddMalformed(
                    diagnostics,
                    recordNumber,
                    recordId,
                    $"Expected {header.FieldCount} columns but found {fields.Length}.");
                continue;
            }

            MapRow(
                exportKind,
                recordNumber,
                recordId,
                values,
                account,
                sourceReference,
                transactions,
                diagnostics);
        }
    }

    private static void ParseWorkbook(
        Stream input,
        XtbExportKind exportKind,
        Account account,
        string sourceReference,
        List<Transaction> transactions,
        List<XtbImportDiagnostic> diagnostics,
        List<XtbSourceRow> sourceRows)
    {
        input.Position = 0;
        using var workbook = new XLWorkbook(input);
        var matches = FindWorkbookHeaders(workbook);
        if (matches.Count != 1 || matches[0].ExportKind != exportKind)
            throw new NotSupportedException("The workbook layout changed after format detection.");

        var match = matches[0];
        var worksheet = match.Worksheet;
        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? match.HeaderRowNumber;

        for (var rowNumber = match.HeaderRowNumber + 1; rowNumber <= lastRow; rowNumber++)
        {
            var row = worksheet.Row(rowNumber);
            var values = ReadWorkbookRow(row, match.Header);
            if (values.Values.All(string.IsNullOrWhiteSpace))
                continue;

            var recordId = GetRecordId(values, exportKind);
            sourceRows.Add(new XtbSourceRow(rowNumber, recordId, values));
            var lastUsedColumn = row.LastCellUsed()?.Address.ColumnNumber ?? 0;
            if (lastUsedColumn > match.Header.FieldCount)
            {
                AddMalformed(
                    diagnostics,
                    rowNumber,
                    recordId,
                    $"Expected at most {match.Header.FieldCount} columns but found data in column {lastUsedColumn}.");
                continue;
            }

            MapRow(
                exportKind,
                rowNumber,
                recordId,
                values,
                account,
                sourceReference,
                transactions,
                diagnostics);
        }
    }

    private static List<WorkbookHeaderMatch> FindWorkbookHeaders(XLWorkbook workbook)
    {
        var matches = new List<WorkbookHeaderMatch>();

        foreach (var worksheet in workbook.Worksheets)
        {
            foreach (var row in worksheet.RowsUsed())
            {
                var cells = row.CellsUsed().ToArray();
                if (cells.Length == 0)
                    continue;

                var indexedNames = cells
                    .Select(cell => (Name: NormalizeHeader(GetCellText(cell)), Index: cell.Address.ColumnNumber - 1))
                    .ToArray();
                if (!TryGetExportKind(indexedNames.Select(item => item.Name), out var exportKind)
                    || indexedNames.Select(item => item.Name)
                        .Distinct(StringComparer.OrdinalIgnoreCase).Count() != indexedNames.Length)
                {
                    continue;
                }

                var columns = indexedNames.ToDictionary(
                    item => item.Name,
                    item => item.Index,
                    StringComparer.OrdinalIgnoreCase);
                var fieldCount = indexedNames.Max(item => item.Index) + 1;
                var header = new XtbTableHeader(columns, fieldCount);
                matches.Add(new WorkbookHeaderMatch(worksheet, row.RowNumber(), exportKind, header));
            }
        }

        return matches;
    }

    private static TextFieldParser CreateCsvParser(TextReader reader)
    {
        var parser = new TextFieldParser(reader)
        {
            TextFieldType = FieldType.Delimited,
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = false
        };
        parser.SetDelimiters(",");
        return parser;
    }

    private static bool TryCreateHeader(
        IReadOnlyList<string> fields,
        out XtbExportKind exportKind,
        [NotNullWhen(true)] out XtbTableHeader? header)
    {
        var normalized = fields.Select(NormalizeHeader).ToArray();
        if (!TryGetExportKind(normalized, out exportKind)
            || normalized.Distinct(StringComparer.OrdinalIgnoreCase).Count() != normalized.Length)
        {
            header = null;
            return false;
        }

        var columns = normalized
            .Select((name, index) => (name, index))
            .ToDictionary(item => item.name, item => item.index, StringComparer.OrdinalIgnoreCase);
        header = new XtbTableHeader(columns, fields.Count);
        return true;
    }

    private static bool TryGetExportKind(IEnumerable<string> headers, out XtbExportKind exportKind)
    {
        var set = new HashSet<string>(headers, StringComparer.OrdinalIgnoreCase);
        if (ClosedPositionHeaders.All(set.Contains))
        {
            exportKind = XtbExportKind.ClosedPositions;
            return true;
        }

        if (OpenPositionHeaders.All(set.Contains))
        {
            exportKind = XtbExportKind.OpenPositions;
            return true;
        }

        if (CashOperationHeaders.All(set.Contains))
        {
            exportKind = XtbExportKind.CashOperations;
            return true;
        }

        exportKind = default;
        return false;
    }

    private static Dictionary<string, string> CreateRowValues(
        XtbTableHeader header,
        IReadOnlyList<string> fields)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, index) in header.Columns)
            values[name] = index < fields.Count ? fields[index] : string.Empty;
        return values;
    }

    private static Dictionary<string, string> ReadWorkbookRow(IXLRow row, XtbTableHeader header)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, index) in header.Columns)
            values[name] = GetCellText(row.Cell(index + 1));
        return values;
    }

    private static string GetCellText(IXLCell cell)
    {
        if (cell.IsEmpty())
            return string.Empty;

        if (cell.DataType == XLDataType.DateTime)
            return cell.GetDateTime().ToString(XtbDateFormat, CultureInfo.InvariantCulture);

        if (cell.DataType == XLDataType.Number)
            return cell.GetDouble().ToString("R", CultureInfo.InvariantCulture);

        return cell.GetString();
    }

    private static void MapRow(
        XtbExportKind exportKind,
        int rowNumber,
        string? recordId,
        IReadOnlyDictionary<string, string> values,
        Account account,
        string sourceReference,
        List<Transaction> transactions,
        List<XtbImportDiagnostic> diagnostics)
    {
        switch (exportKind)
        {
            case XtbExportKind.ClosedPositions:
                MapClosedPosition(rowNumber, recordId, values, account, sourceReference, transactions, diagnostics);
                break;
            case XtbExportKind.OpenPositions:
                MapOpenPosition(rowNumber, recordId, values, account, sourceReference, transactions, diagnostics);
                break;
            case XtbExportKind.CashOperations:
                MapCashOperation(rowNumber, recordId, values, account, sourceReference, transactions, diagnostics);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(exportKind), exportKind, "Unsupported XTB export kind.");
        }
    }

    private static void MapClosedPosition(
        int rowNumber,
        string? recordId,
        IReadOnlyDictionary<string, string> values,
        Account account,
        string sourceReference,
        List<Transaction> transactions,
        List<XtbImportDiagnostic> diagnostics)
    {
        if (!TryReadPosition(values, rowNumber, recordId, out var position, diagnostics, isClosed: true))
            return;

        var closeTime = position.CloseTime.GetValueOrDefault();
        var closePrice = position.ClosePrice.GetValueOrDefault();
        transactions.Add(new PurchaseTransaction(
            new TransactionId(Guid.NewGuid()),
            account,
            position.OpenTime,
            CreateTransactionSource(sourceReference, position.OpenTime),
            position.Instrument,
            position.Quantity,
            position.OpenPrice,
            position.Commission));
        transactions.Add(new SaleTransaction(
            new TransactionId(Guid.NewGuid()),
            account,
            closeTime,
            CreateTransactionSource(sourceReference, closeTime),
            position.Instrument,
            position.Quantity,
            closePrice,
            position.Commission));
    }

    private static void MapOpenPosition(
        int rowNumber,
        string? recordId,
        IReadOnlyDictionary<string, string> values,
        Account account,
        string sourceReference,
        List<Transaction> transactions,
        List<XtbImportDiagnostic> diagnostics)
    {
        if (!TryReadPosition(values, rowNumber, recordId, out var position, diagnostics, isClosed: false))
            return;

        transactions.Add(new PurchaseTransaction(
            new TransactionId(Guid.NewGuid()),
            account,
            position.OpenTime,
            CreateTransactionSource(sourceReference, position.OpenTime),
            position.Instrument,
            position.Quantity,
            position.OpenPrice,
            position.Commission));
    }

    private static bool TryReadPosition(
        IReadOnlyDictionary<string, string> values,
        int rowNumber,
        string? recordId,
        [NotNullWhen(true)] out PositionData? position,
        List<XtbImportDiagnostic> diagnostics,
        bool isClosed)
    {
        position = null;
        var requiredFields = isClosed
            ? new[] { "Type", "Symbol", "Volume", "Open time", "Open price", "Close time", "Close price", "Commission" }
            : new[] { "Type", "Symbol", "Volume", "Open time", "Open price", "Commission" };
        if (!TryRequireFields(values, requiredFields, rowNumber, recordId, diagnostics))
            return false;

        if (!values["Type"].Trim().Equals("BUY", StringComparison.OrdinalIgnoreCase))
        {
            AddMalformed(diagnostics, rowNumber, recordId, "Only BUY positions are supported.");
            return false;
        }

        if (!TryCreateInstrument(values["Symbol"], out var instrument, out var instrumentError))
        {
            AddMalformed(diagnostics, rowNumber, recordId, instrumentError);
            return false;
        }

        if (!TryParsePositiveDecimal(values["Volume"], out var quantity))
        {
            AddMalformed(diagnostics, rowNumber, recordId, "Volume must be a positive invariant decimal.");
            return false;
        }

        if (!TryParsePositiveDecimal(values["Open price"], out var openPrice))
        {
            AddMalformed(diagnostics, rowNumber, recordId, "Open price must be a positive invariant decimal.");
            return false;
        }

        if (!TryParseDate(values["Open time"], out var openTime, out var openTimeError))
        {
            AddMalformed(diagnostics, rowNumber, recordId, $"Open time {openTimeError}");
            return false;
        }

        if (!TryParseDecimal(values["Commission"], out var commission))
        {
            AddMalformed(diagnostics, rowNumber, recordId, "Commission must be an invariant decimal.");
            return false;
        }

        DateTimeOffset? closeTime = null;
        decimal? closePrice = null;
        if (isClosed)
        {
            if (!TryParseDate(values["Close time"], out var parsedCloseTime, out var closeTimeError))
            {
                AddMalformed(diagnostics, rowNumber, recordId, $"Close time {closeTimeError}");
                return false;
            }

            if (!TryParsePositiveDecimal(values["Close price"], out var parsedClosePrice))
            {
                AddMalformed(diagnostics, rowNumber, recordId, "Close price must be a positive invariant decimal.");
                return false;
            }

            closeTime = parsedCloseTime;
            closePrice = parsedClosePrice;
        }

        if (!TryGetMagnitude(commission, out var fee))
        {
            AddMalformed(diagnostics, rowNumber, recordId, "Commission is outside the supported decimal range.");
            return false;
        }

        position = new PositionData(
            instrument,
            quantity,
            openTime,
            openPrice,
            fee,
            closeTime,
            closePrice);
        return true;
    }

    private static void MapCashOperation(
        int rowNumber,
        string? recordId,
        IReadOnlyDictionary<string, string> values,
        Account account,
        string sourceReference,
        List<Transaction> transactions,
        List<XtbImportDiagnostic> diagnostics)
    {
        if (!TryRequireFields(values, ["ID", "Type"], rowNumber, recordId, diagnostics))
            return;

        var operation = values["Type"].Trim();
        if (operation.Equals("deposit", StringComparison.OrdinalIgnoreCase))
        {
            AddCashTransaction(
                values,
                rowNumber,
                recordId,
                sourceReference,
                diagnostics,
                (amount, date, source) => new ContributionTransaction(
                    new TransactionId(Guid.NewGuid()), account, date, source, amount, account.BaseCurrency),
                transactions);
            return;
        }

        if (operation.Equals("withdrawal", StringComparison.OrdinalIgnoreCase))
        {
            AddCashTransaction(
                values,
                rowNumber,
                recordId,
                sourceReference,
                diagnostics,
                (amount, date, source) => new WithdrawalTransaction(
                    new TransactionId(Guid.NewGuid()), account, date, source, amount, account.BaseCurrency),
                transactions);
            return;
        }

        if (operation.Equals("Stock purchase", StringComparison.OrdinalIgnoreCase)
            || operation.Equals("close trade", StringComparison.OrdinalIgnoreCase))
        {
            MapCashTrade(
                operation,
                rowNumber,
                recordId,
                values,
                account,
                sourceReference,
                transactions,
                diagnostics);
            return;
        }

        if (operation.Equals("DIVIDENT", StringComparison.OrdinalIgnoreCase))
        {
            MapCashInstrumentOperation(
                rowNumber,
                recordId,
                values,
                sourceReference,
                transactions,
                diagnostics,
                (instrument, amount, date, source) => new DividendTransaction(
                    new TransactionId(Guid.NewGuid()),
                    account,
                    date,
                    source,
                    instrument,
                    amount,
                    account.BaseCurrency));
            return;
        }

        if (operation.Equals("Withholding tax", StringComparison.OrdinalIgnoreCase))
        {
            AddCashTransaction(
                values,
                rowNumber,
                recordId,
                sourceReference,
                diagnostics,
                (amount, date, source) => new FeeTransaction(
                    new TransactionId(Guid.NewGuid()), account, date, source, amount, account.BaseCurrency),
                transactions);
            return;
        }

        if (operation.Equals("Free-funds Interest", StringComparison.OrdinalIgnoreCase))
        {
            AddCashTransaction(
                values,
                rowNumber,
                recordId,
                sourceReference,
                diagnostics,
                (amount, date, source) => new InterestTransaction(
                    new TransactionId(Guid.NewGuid()), account, date, source, amount, account.BaseCurrency),
                transactions);
            return;
        }

        diagnostics.Add(new XtbImportDiagnostic(
            rowNumber,
            recordId,
            XtbDiagnosticKind.UnknownOperation,
            $"Unknown cash operation type '{operation}'."));
    }

    private static void AddCashTransaction(
        IReadOnlyDictionary<string, string> values,
        int rowNumber,
        string? recordId,
        string sourceReference,
        List<XtbImportDiagnostic> diagnostics,
        Func<decimal, DateTimeOffset, TransactionSource, Transaction> createTransaction,
        List<Transaction> transactions)
    {
        if (!TryRequireFields(values, ["Time", "Amount"], rowNumber, recordId, diagnostics))
            return;

        if (!TryReadCashAmount(values["Amount"], rowNumber, recordId, out var amount, diagnostics))
            return;

        if (!TryParseDate(values["Time"], out var date, out var dateError))
        {
            AddMalformed(diagnostics, rowNumber, recordId, $"Time {dateError}");
            return;
        }

        transactions.Add(createTransaction(
            amount,
            date,
            CreateTransactionSource(sourceReference, date)));
    }

    private static void MapCashTrade(
        string operation,
        int rowNumber,
        string? recordId,
        IReadOnlyDictionary<string, string> values,
        Account account,
        string sourceReference,
        List<Transaction> transactions,
        List<XtbImportDiagnostic> diagnostics)
    {
        if (!TryRequireFields(values, ["Time", "Comment", "Symbol", "Amount"], rowNumber, recordId, diagnostics))
            return;

        if (!TryParseDecimal(values["Amount"], out _))
        {
            AddMalformed(diagnostics, rowNumber, recordId, "Amount must be an invariant decimal.");
            return;
        }

        if (!TryParseDate(values["Time"], out var date, out var dateError))
        {
            AddMalformed(diagnostics, rowNumber, recordId, $"Time {dateError}");
            return;
        }

        if (!TryCreateInstrument(values["Symbol"], out var instrument, out var instrumentError))
        {
            AddMalformed(diagnostics, rowNumber, recordId, instrumentError);
            return;
        }

        var match = TradeCommentPattern.Match(values["Comment"].Trim());
        var expectedAction = operation.Equals("Stock purchase", StringComparison.OrdinalIgnoreCase)
            ? "OPEN"
            : "CLOSE";
        if (!match.Success
            || !match.Groups["action"].Value.Equals(expectedAction, StringComparison.OrdinalIgnoreCase)
            || !match.Groups["side"].Value.Equals("BUY", StringComparison.OrdinalIgnoreCase)
            || !TryParsePositiveDecimal(match.Groups["quantity"].Value, out var quantity)
            || !TryParsePositiveDecimal(match.Groups["price"].Value, out var unitPrice))
        {
            AddMalformed(
                diagnostics,
                rowNumber,
                recordId,
                $"Comment must contain '{expectedAction} BUY <quantity> @ <price>' using positive invariant decimals.");
            return;
        }

        var source = CreateTransactionSource(sourceReference, date);
        Transaction transaction = operation.Equals("Stock purchase", StringComparison.OrdinalIgnoreCase)
            ? new PurchaseTransaction(
                new TransactionId(Guid.NewGuid()), account, date, source, instrument, quantity, unitPrice, 0m)
            : new SaleTransaction(
                new TransactionId(Guid.NewGuid()), account, date, source, instrument, quantity, unitPrice, 0m);
        transactions.Add(transaction);
    }

    private static void MapCashInstrumentOperation(
        int rowNumber,
        string? recordId,
        IReadOnlyDictionary<string, string> values,
        string sourceReference,
        List<Transaction> transactions,
        List<XtbImportDiagnostic> diagnostics,
        Func<Instrument, decimal, DateTimeOffset, TransactionSource, Transaction> createTransaction)
    {
        if (!TryRequireFields(values, ["Time", "Symbol", "Amount"], rowNumber, recordId, diagnostics))
            return;

        if (!TryReadCashAmount(values["Amount"], rowNumber, recordId, out var amount, diagnostics))
            return;

        if (!TryParseDate(values["Time"], out var date, out var dateError))
        {
            AddMalformed(diagnostics, rowNumber, recordId, $"Time {dateError}");
            return;
        }

        if (!TryCreateInstrument(values["Symbol"], out var instrument, out var instrumentError))
        {
            AddMalformed(diagnostics, rowNumber, recordId, instrumentError);
            return;
        }

        transactions.Add(createTransaction(
            instrument,
            amount,
            date,
            CreateTransactionSource(sourceReference, date)));
    }

    private static bool TryReadCashAmount(
        string value,
        int rowNumber,
        string? recordId,
        out decimal amount,
        List<XtbImportDiagnostic> diagnostics)
    {
        if (TryParseDecimal(value, out var rawAmount)
            && TryGetMagnitude(rawAmount, out var magnitude)
            && magnitude > 0m)
        {
            amount = magnitude;
            return true;
        }

        amount = 0m;
        AddMalformed(
            diagnostics,
            rowNumber,
            recordId,
            "Amount must be a non-zero invariant decimal within the supported range.");
        return false;
    }

    private static bool TryCreateInstrument(
        string symbol,
        [NotNullWhen(true)] out Instrument? instrument,
        out string error)
    {
        var normalizedSymbol = symbol.Trim().ToUpperInvariant();
        var suffixIndex = normalizedSymbol.LastIndexOf('.');
        var suffix = suffixIndex < 0 ? string.Empty : normalizedSymbol[(suffixIndex + 1)..];
        var currency = suffix switch
        {
            "PL" => CurrencyCode.PLN,
            "US" => CurrencyCode.USD,
            "UK" => CurrencyCode.GBP,
            "DE" => CurrencyCode.EUR,
            _ => CurrencyCode.Unknown
        };

        if (currency == CurrencyCode.Unknown || suffixIndex <= 0)
        {
            instrument = null;
            error = "Symbol has an unsupported or missing currency suffix.";
            return false;
        }

        var ticker = normalizedSymbol[..suffixIndex];
        var type = ticker switch
        {
            "CSPX" or "EUNL" => InstrumentType.ETF,
            "CDR" or "NVDA" or "PKO" or "AAPL" => InstrumentType.Stock,
            _ => InstrumentType.Other
        };
        var idHash = SHA256.HashData(Encoding.UTF8.GetBytes(normalizedSymbol));
        instrument = new Instrument(
            new InstrumentId(new Guid(idHash.AsSpan(0, 16))),
            type,
            currency,
            normalizedSymbol,
            normalizedSymbol);
        error = string.Empty;
        return true;
    }

    private static bool TryParseDate(string value, out DateTimeOffset date, out string error)
    {
        if (!DateTime.TryParseExact(
                value.Trim(),
                XtbDateFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var localDateTime))
        {
            date = default;
            error = "must use format dd.MM.yyyy HH:mm:ss.";
            return false;
        }

        if (WarsawTimeZone.IsInvalidTime(localDateTime))
        {
            date = default;
            error = "does not exist in Europe/Warsaw due to a daylight-saving transition.";
            return false;
        }

        if (WarsawTimeZone.IsAmbiguousTime(localDateTime))
        {
            date = default;
            error = "is ambiguous in Europe/Warsaw due to a daylight-saving transition.";
            return false;
        }

        date = new DateTimeOffset(localDateTime, WarsawTimeZone.GetUtcOffset(localDateTime));
        error = string.Empty;
        return true;
    }

    private static bool TryParsePositiveDecimal(string value, out decimal result) =>
        TryParseDecimal(value, out result) && result > 0m;

    private static bool TryParseDecimal(string value, out decimal result) =>
        decimal.TryParse(
            value.Trim(),
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out result);

    private static bool TryGetMagnitude(decimal value, out decimal magnitude)
    {
        if (value == decimal.MinValue)
        {
            magnitude = 0m;
            return false;
        }

        magnitude = Math.Abs(value);
        return true;
    }

    private static bool TryRequireFields(
        IReadOnlyDictionary<string, string> values,
        IEnumerable<string> requiredFields,
        int rowNumber,
        string? recordId,
        List<XtbImportDiagnostic> diagnostics)
    {
        foreach (var field in requiredFields)
        {
            if (values.TryGetValue(field, out var value) && !string.IsNullOrWhiteSpace(value))
                continue;

            AddMalformed(diagnostics, rowNumber, recordId, $"Required field '{field}' is empty.");
            return false;
        }

        return true;
    }

    private static string? GetRecordId(IReadOnlyDictionary<string, string> values, XtbExportKind exportKind)
    {
        var field = exportKind == XtbExportKind.CashOperations ? "ID" : "Position";
        return values.TryGetValue(field, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : null;
    }

    private static TransactionSource CreateTransactionSource(string reference, DateTimeOffset observedAt) =>
        new(SourceKind.File, reference, observedAt);

    private static string CreateSourceReference(Stream input, XtbExportKind exportKind)
    {
        input.Position = 0;
        using var hash = SHA256.Create();
        var digest = Convert.ToHexString(hash.ComputeHash(input)).ToLowerInvariant();
        return $"xtb:{exportKind.ToString().ToLowerInvariant()}:{digest}";
    }

    private static MemoryStream BufferInput(Stream input)
    {
        var buffer = new MemoryStream();
        input.CopyTo(buffer);
        buffer.Position = 0;
        return buffer;
    }

    private static void EnsureReadable(Stream input)
    {
        if (!input.CanRead)
            throw new ArgumentException("The input stream must be readable.", nameof(input));
    }

    private static string NormalizeHeader(string value) =>
        value.Trim().TrimStart('\uFEFF');

    private static bool IsBlank(IEnumerable<string> fields) =>
        fields.All(string.IsNullOrWhiteSpace);

    private static void AddMalformed(
        List<XtbImportDiagnostic> diagnostics,
        int rowNumber,
        string? recordId,
        string reason) =>
        diagnostics.Add(new XtbImportDiagnostic(
            rowNumber,
            recordId,
            XtbDiagnosticKind.MalformedRow,
            reason));

    private sealed record PositionData(
        Instrument Instrument,
        decimal Quantity,
        DateTimeOffset OpenTime,
        decimal OpenPrice,
        decimal Commission,
        DateTimeOffset? CloseTime,
        decimal? ClosePrice);

    private sealed record XtbTableHeader(
        IReadOnlyDictionary<string, int> Columns,
        int FieldCount);

    private sealed record WorkbookHeaderMatch(
        IXLWorksheet Worksheet,
        int HeaderRowNumber,
        XtbExportKind ExportKind,
        XtbTableHeader Header);
}
