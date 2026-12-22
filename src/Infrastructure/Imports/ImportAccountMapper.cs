using InvestAdvisor.Domain;
using InvestAdvisor.Domain.Accounts;
using InvestAdvisor.Infrastructure.Persistence;

namespace InvestAdvisor.Infrastructure.Imports;

internal static class ImportAccountMapper
{
    public static Account ToDomain(ImportAccount account)
    {
        var domainId = new AccountId(account.Id);
        var broker = new Broker(
            new BrokerId(account.BrokerId),
            account.BrokerName,
            account.BrokerAccountNumberLabel);
        var currency = (CurrencyCode)account.BaseCurrency;

        return account.Kind switch
        {
            ImportAccountKind.OrdinaryBrokerage => new OrdinaryBrokerageAccount(
                domainId, broker, currency, account.AccountNumberLabel),
            ImportAccountKind.Ike => new IkeAccount(
                domainId, broker, currency, account.AccountNumberLabel),
            ImportAccountKind.Ikze => new IkzeAccount(
                domainId, broker, currency, account.AccountNumberLabel),
            ImportAccountKind.Oki => new OkiAccount(
                domainId, broker, currency, account.AccountNumberLabel),
            _ => throw new InvalidOperationException("The persisted account type is not supported.")
        };
    }
}
