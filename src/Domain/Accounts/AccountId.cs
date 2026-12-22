namespace InvestAdvisor.Domain.Accounts;

public readonly record struct AccountId
{
    public AccountId(Guid value)
    {
        if (value == Guid.Empty)
            throw new DomainValidationException("AccountId must not be empty.");

        Value = value;
    }

    public Guid Value { get; }
}
