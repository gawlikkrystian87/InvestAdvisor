namespace InvestAdvisor.Domain.Accounts;

public sealed class IkeAccount : Account
{
    public IkeAccount(
        AccountId id,
        Broker broker,
        CurrencyCode baseCurrency,
        string? accountNumberLabel = null)
        : base(id, broker, baseCurrency, accountNumberLabel)
    {
    }
}
