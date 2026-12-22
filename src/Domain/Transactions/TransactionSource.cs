namespace InvestAdvisor.Domain.Transactions;

public sealed class TransactionSource
{
    public TransactionSource(
        SourceKind kind,
        string reference,
        DateTimeOffset observedAt)
    {
        if (kind == SourceKind.Unknown)
            throw new DomainValidationException("Transaction source kind must not be Unknown.");
        if (string.IsNullOrWhiteSpace(reference))
            throw new DomainValidationException("Transaction source reference must not be empty.");
        if (observedAt == default)
            throw new DomainValidationException("Transaction source observed timestamp must be provided.");

        Kind = kind;
        Reference = reference.Trim();
        ObservedAt = observedAt;
    }

    public SourceKind Kind { get; }

    public string Reference { get; }

    public DateTimeOffset ObservedAt { get; }
}
