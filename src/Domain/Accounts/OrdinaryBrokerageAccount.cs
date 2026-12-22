namespace InvestAdvisor.Domain.Accounts;

public sealed class OrdinaryBrokerageAccount : Account
{
    public OrdinaryBrokerageAccount(
        AccountId id,
        Broker broker,
        CurrencyCode baseCurrency,
        string? accountNumberLabel = null)
        : base(id, broker, baseCurrency, accountNumberLabel)
    {
    }
}
