using ClosedXML.Excel;
using InvestAdvisor.Domain;
using InvestAdvisor.Domain.Accounts;
using InvestAdvisor.Domain.Instruments;
using InvestAdvisor.Domain.Transactions;
using InvestAdvisor.Infrastructure.Imports.Brokers.Xtb;

namespace InvestAdvisor.Infrastructure.Tests;

public sealed class XtbTransactionImporterTests
{
    private readonly XtbTransactionImporter importer = new();

    [Fact]
    public void Imports_closed_positions_as_purchase_and_sale_with_warsaw_timestamps()
    {
        using var input = OpenFixture("xtb_closed_positions_sample.csv");

        var result = importer.Import(input, "closed-account-12345678.csv", CreateAccount());

        Assert.Equal(XtbFileFormat.Csv, result.FileFormat);
        Assert.Equal(XtbExportKind.ClosedPositions, result.ExportKind);
        Assert.Empty(result.Diagnostics);
        Assert.Equal(8, result.Transactions.Count);

        var purchase = Assert.Single(
            result.Transactions.OfType<PurchaseTransaction>(),
            transaction => transaction.Instrument.Ticker == "CDR.PL");
        var sale = Assert.Single(
            result.Transactions.OfType<SaleTransaction>(),
            transaction => transaction.Instrument.Ticker == "CDR.PL");

        Assert.Equal(10m, purchase.Quantity);
        Assert.Equal(105.5m, purchase.UnitPrice);
        Assert.Equal(new DateTimeOffset(2026, 1, 10, 15, 32, 10, TimeSpan.FromHours(1)), purchase.OperationDate);
        Assert.Equal(new DateTimeOffset(2026, 5, 20, 11, 4, 49, TimeSpan.FromHours(2)), sale.OperationDate);
        Assert.Equal(purchase.OperationDate, purchase.Source.ObservedAt);
        Assert.Equal(SourceKind.File, purchase.Source.Kind);
        Assert.StartsWith("xtb:closedpositions:", purchase.Source.Reference, StringComparison.Ordinal);
        Assert.DoesNotContain("12345678", purchase.Source.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Imports_open_positions_as_purchases()
    {
        using var input = OpenFixture("xtb_open_positions_sample.csv");

        var result = importer.Import(input, "open.csv", CreateAccount());

        Assert.Equal(XtbExportKind.OpenPositions, result.ExportKind);
        Assert.Empty(result.Diagnostics);
        Assert.Equal(2, result.Transactions.Count);
        Assert.All(result.Transactions, transaction => Assert.IsType<PurchaseTransaction>(transaction));
        var aapl = result.Transactions.OfType<PurchaseTransaction>()
            .Single(transaction => transaction.Instrument.Ticker == "AAPL.US");
        Assert.Equal(InstrumentType.Stock, aapl.Instrument.Type);
        Assert.Equal(CurrencyCode.USD, aapl.Instrument.Currency);
        Assert.Equal(8m, aapl.Quantity);
        Assert.Equal(780m, aapl.UnitPrice);
    }

    [Fact]
    public void Maps_cash_operations_to_typed_transactions_and_preserves_rows()
    {
        using var input = OpenFixture("xtb_cash_operations_sample.csv");

        var result = importer.Import(input, "cash.csv", CreateAccount());

        Assert.Equal(XtbExportKind.CashOperations, result.ExportKind);
        Assert.Empty(result.Diagnostics);
        Assert.Equal(15, result.Transactions.Count);
        Assert.Single(result.Transactions.OfType<ContributionTransaction>());
        Assert.Single(result.Transactions.OfType<WithdrawalTransaction>());
        Assert.Equal(6, result.Transactions.OfType<PurchaseTransaction>().Count());
        Assert.Equal(4, result.Transactions.OfType<SaleTransaction>().Count());
        var dividend = Assert.Single(result.Transactions.OfType<DividendTransaction>());
        var fee = Assert.Single(result.Transactions.OfType<FeeTransaction>());
        var interest = Assert.Single(result.Transactions.OfType<InterestTransaction>());
        Assert.Equal(8m, dividend.Amount);
        Assert.Equal(1.2m, fee.Amount);
        Assert.Equal(14.35m, interest.Amount);

        var aaplPurchase = result.Transactions.OfType<PurchaseTransaction>()
            .Single(transaction => transaction.Instrument.Ticker == "AAPL.US");
        Assert.Equal(8m, aaplPurchase.Quantity);
        Assert.Equal(780m, aaplPurchase.UnitPrice);
        Assert.Equal(CurrencyCode.PLN, result.Transactions.OfType<DividendTransaction>().Single().Currency);
        Assert.Equal(CurrencyCode.PLN, result.Transactions.OfType<FeeTransaction>().Single().Currency);
        Assert.Equal(15, result.SourceRows.Count);
        Assert.Equal("AAPL.US USD 0.2500/SHR", result.SourceRows
            .Single(row => row.RecordId == "49102344").Values["Comment"]);
    }

    [Fact]
    public void Returns_row_diagnostics_for_unknown_operations_and_malformed_trade_comments()
    {
        const string csv = """
            ID,Type,Time,Comment,Symbol,Amount
            1,Rebate,10.01.2026 09:15:22,Unrecognized,,5.0
            2,deposit,10.01.2026 09:15:22,Missing amount,,
            3,Stock purchase,10.01.2026 09:15:22,OPEN BUY eight @ 10,CDR.PL,-80.0
            """;
        using var input = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));

        var result = importer.Import(input, "cash.csv", CreateAccount());

        Assert.Empty(result.Transactions);
        Assert.Equal(3, result.Diagnostics.Count);
        Assert.Equal(XtbDiagnosticKind.UnknownOperation, result.Diagnostics[0].Kind);
        Assert.Equal("1", result.Diagnostics[0].RecordId);
        Assert.All(result.Diagnostics.Skip(1), diagnostic =>
            Assert.Equal(XtbDiagnosticKind.MalformedRow, diagnostic.Kind));
        Assert.Equal(3, result.SourceRows.Count);
    }

    [Fact]
    public void Returns_a_malformed_row_diagnostic_for_an_unsupported_symbol_suffix()
    {
        const string csv = """
            Position,Symbol,Type,Volume,Open time,Open price,Market price,Purchase value,Commission,Swap,Rollover,Gross P/L,Net P/L,Comment
            1,ABC.XY,BUY,1,10.01.2026 09:15:22,10,10,10,0,0,0,0,0,
            """;
        using var input = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));

        var result = importer.Import(input, "open.csv", CreateAccount());

        Assert.Empty(result.Transactions);
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(XtbDiagnosticKind.MalformedRow, diagnostic.Kind);
        Assert.Equal("1", diagnostic.RecordId);
        Assert.Contains("suffix", diagnostic.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Detects_and_imports_equivalent_xlsx_worksheet_layouts()
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.AddWorksheet("Open positions");
        var headers = new[]
        {
            "Position", "Symbol", "Type", "Volume", "Open time", "Open price",
            "Market price", "Purchase value", "Commission", "Swap", "Rollover",
            "Gross P/L", "Net P/L", "Comment"
        };
        for (var index = 0; index < headers.Length; index++)
            worksheet.Cell(1, index + 1).Value = headers[index];

        worksheet.Cell(2, 1).Value = 10;
        worksheet.Cell(2, 2).Value = "AAPL.US";
        worksheet.Cell(2, 3).Value = "BUY";
        worksheet.Cell(2, 4).Value = 8m;
        worksheet.Cell(2, 5).Value = new DateTime(2026, 3, 3, 17, 12, 44);
        worksheet.Cell(2, 6).Value = 780m;
        worksheet.Cell(2, 7).Value = 825m;
        worksheet.Cell(2, 8).Value = 6240m;
        worksheet.Cell(2, 9).Value = 0m;
        worksheet.Cell(2, 10).Value = 0m;
        worksheet.Cell(2, 11).Value = 0m;
        worksheet.Cell(2, 12).Value = 360m;
        worksheet.Cell(2, 13).Value = 360m;
        worksheet.Cell(2, 14).Value = string.Empty;

        using var input = new MemoryStream();
        workbook.SaveAs(input);
        input.Position = 0;

        var result = importer.Import(input, "open.xlsx", CreateAccount());

        Assert.Equal(XtbFileFormat.Xlsx, result.FileFormat);
        Assert.Equal(XtbExportKind.OpenPositions, result.ExportKind);
        Assert.Empty(result.Diagnostics);
        var purchase = Assert.Single(result.Transactions.OfType<PurchaseTransaction>());
        Assert.Equal(780m, purchase.UnitPrice);
        Assert.Equal(new DateTimeOffset(2026, 3, 3, 17, 12, 44, TimeSpan.FromHours(1)), purchase.OperationDate);
    }

    [Fact]
    public void Reuses_importer_without_leaking_rows_between_file_calls()
    {
        using var firstInput = OpenFixture("xtb_open_positions_sample.csv");
        using var secondInput = OpenFixture("xtb_cash_operations_sample.csv");
        using var repeatedInput = OpenFixture("xtb_open_positions_sample.csv");

        var firstResult = importer.Import(firstInput, "open.csv", CreateAccount());
        var secondResult = importer.Import(secondInput, "cash.csv", CreateAccount());
        var repeatedResult = importer.Import(repeatedInput, "open-again.csv", CreateAccount());

        Assert.Equal(2, firstResult.Transactions.Count);
        Assert.Equal(15, secondResult.Transactions.Count);
        Assert.Equal(2, firstResult.SourceRows.Count);
        Assert.Equal(15, secondResult.SourceRows.Count);
        Assert.Equal(
            firstResult.Transactions.OfType<PurchaseTransaction>().First().Instrument.Id,
            repeatedResult.Transactions.OfType<PurchaseTransaction>().First().Instrument.Id);
        Assert.Equal(2, repeatedResult.SourceRows.Count);
    }

    private static FileStream OpenFixture(string fileName) =>
        File.OpenRead(Path.Combine(
            AppContext.BaseDirectory,
            "TestData",
            "XTB",
            fileName));

    private static OrdinaryBrokerageAccount CreateAccount() =>
        new(
            new AccountId(Guid.NewGuid()),
            new Broker(new BrokerId(Guid.NewGuid()), "XTB"),
            CurrencyCode.PLN);
}
