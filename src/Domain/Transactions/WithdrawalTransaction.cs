using InvestAdvisor.Domain.Accounts;

namespace InvestAdvisor.Domain.Transactions;

public sealed class WithdrawalTransaction : Transaction
{
    public WithdrawalTransaction(
        TransactionId id,
        Account account,
        DateTimeOffset operationDate,
        TransactionSource source,
        decimal amount,
        CurrencyCode currency)
        : base(id, account, operationDate, source)
    {
        ValidatePositiveAmount("Withdrawal amount", amount);
        ValidateCurrency(currency, "Withdrawal currency");

        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }

    public CurrencyCode Currency { get; }
}
