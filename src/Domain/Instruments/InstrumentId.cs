namespace InvestAdvisor.Domain.Instruments;

public readonly record struct InstrumentId
{
    public InstrumentId(Guid value)
    {
        if (value == Guid.Empty)
            throw new DomainValidationException("InstrumentId must not be empty.");

        Value = value;
    }

    public Guid Value { get; }
}
