namespace InvestAdvisor.Domain.Accounts;

public sealed class OkiAccount : Account
{
    public OkiAccount(
        AccountId id,
        Broker broker,
        CurrencyCode baseCurrency,
        string? accountNumberLabel = null)
        : base(id, broker, baseCurrency, accountNumberLabel)
    {
    }
}
