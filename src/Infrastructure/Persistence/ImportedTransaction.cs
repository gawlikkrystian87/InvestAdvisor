namespace InvestAdvisor.Infrastructure.Persistence;

public sealed class ImportedTransaction
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public Guid? ImportJobId { get; set; }

    public required string Type { get; set; }

    public DateTimeOffset OperationDateUtc { get; set; }

    public short OperationOffsetMinutes { get; set; }

    public int SourceKind { get; set; }

    public required string SourceReference { get; set; }

    public DateTimeOffset SourceObservedAtUtc { get; set; }

    public Guid? InstrumentId { get; set; }

    public int? InstrumentType { get; set; }

    public int? InstrumentCurrency { get; set; }

    public string? InstrumentName { get; set; }

    public string? InstrumentTicker { get; set; }

    public decimal? Quantity { get; set; }

    public decimal? UnitPrice { get; set; }

    public decimal? Fee { get; set; }

    public decimal? Amount { get; set; }

    public int? Currency { get; set; }

    public int? SourceCurrency { get; set; }

    public decimal? SourceAmount { get; set; }

    public int? TargetCurrency { get; set; }

    public decimal? TargetAmount { get; set; }
}
