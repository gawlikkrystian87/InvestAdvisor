using InvestAdvisor.Domain.Accounts;

namespace InvestAdvisor.Domain.Transactions;

public sealed class ContributionTransaction : Transaction
{
    public ContributionTransaction(
        TransactionId id,
        Account account,
        DateTimeOffset operationDate,
        TransactionSource source,
        decimal amount,
        CurrencyCode currency)
        : base(id, account, operationDate, source)
    {
        ValidatePositiveAmount("Contribution amount", amount);
        ValidateCurrency(currency, "Contribution currency");

        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }

    public CurrencyCode Currency { get; }
}
