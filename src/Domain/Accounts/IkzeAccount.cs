namespace InvestAdvisor.Domain.Accounts;

public sealed class IkzeAccount : Account
{
    public IkzeAccount(
        AccountId id,
        Broker broker,
        CurrencyCode baseCurrency,
        string? accountNumberLabel = null)
        : base(id, broker, baseCurrency, accountNumberLabel)
    {
    }
}
