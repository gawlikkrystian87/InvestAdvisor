using InvestAdvisor.Domain.Accounts;

namespace InvestAdvisor.Domain.Transactions;

public sealed class InterestTransaction : Transaction
{
    public InterestTransaction(
        TransactionId id,
        Account account,
        DateTimeOffset operationDate,
        TransactionSource source,
        decimal amount,
        CurrencyCode currency)
        : base(id, account, operationDate, source)
    {
        ValidatePositiveAmount("Interest amount", amount);
        ValidateCurrency(currency, "Interest currency");

        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }

    public CurrencyCode Currency { get; }
}
