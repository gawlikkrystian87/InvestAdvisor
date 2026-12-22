using InvestAdvisor.Domain.Accounts;

namespace InvestAdvisor.Domain.Transactions;

public sealed class FeeTransaction : Transaction
{
    public FeeTransaction(
        TransactionId id,
        Account account,
        DateTimeOffset operationDate,
        TransactionSource source,
        decimal amount,
        CurrencyCode currency)
        : base(id, account, operationDate, source)
    {
        ValidatePositiveAmount("Fee amount", amount);
        ValidateCurrency(currency, "Fee currency");

        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }

    public CurrencyCode Currency { get; }
}
