namespace InvestAdvisor.Domain.Transactions;

public readonly record struct TransactionId
{
    public TransactionId(Guid value)
    {
        if (value == Guid.Empty)
            throw new DomainValidationException("TransactionId must not be empty.");

        Value = value;
    }

    public Guid Value { get; }
}
