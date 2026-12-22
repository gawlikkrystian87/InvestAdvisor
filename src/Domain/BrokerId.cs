namespace InvestAdvisor.Domain;

public readonly record struct BrokerId
{
    public BrokerId(Guid value)
    {
        if (value == Guid.Empty)
            throw new DomainValidationException("BrokerId must not be empty.");

        Value = value;
    }

    public Guid Value { get; }
}
