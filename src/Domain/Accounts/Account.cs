namespace InvestAdvisor.Domain.Accounts;

public abstract class Account
{
    protected Account(
        AccountId id,
        Broker broker,
        CurrencyCode baseCurrency,
        string? accountNumberLabel)
    {
        if (broker is null)
            throw new DomainValidationException("Account broker must be provided.");
        if (baseCurrency == CurrencyCode.Unknown)
            throw new DomainValidationException("Account base currency must not be Unknown.");

        Id = id;
        Broker = broker;
        BaseCurrency = baseCurrency;
        AccountNumberLabel = string.IsNullOrWhiteSpace(accountNumberLabel)
            ? null
            : accountNumberLabel.Trim();
    }

    public AccountId Id { get; }

    public Broker Broker { get; }

    public CurrencyCode BaseCurrency { get; }

    public string? AccountNumberLabel { get; }
}
