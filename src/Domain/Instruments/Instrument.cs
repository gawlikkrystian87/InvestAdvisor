namespace InvestAdvisor.Domain.Instruments;

public sealed class Instrument
{
    public Instrument(
        InstrumentId id,
        InstrumentType type,
        CurrencyCode currency,
        string name,
        string? ticker = null)
    {
        if (type == InstrumentType.Unknown)
            throw new DomainValidationException("InstrumentType must not be Unknown.");
        if (currency == CurrencyCode.Unknown)
            throw new DomainValidationException("Instrument currency must not be Unknown.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainValidationException("Instrument name must not be empty.");

        Id = id;
        Type = type;
        Currency = currency;
        Name = name.Trim();
        Ticker = string.IsNullOrWhiteSpace(ticker) ? null : ticker.Trim();
    }

    public InstrumentId Id { get; }

    public InstrumentType Type { get; }

    public CurrencyCode Currency { get; }

    public string Name { get; }

    public string? Ticker { get; }
}
