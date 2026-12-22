using InvestAdvisor.Domain.Accounts;

namespace InvestAdvisor.Domain.Transactions;

public sealed class CurrencyExchangeTransaction : Transaction
{
    public CurrencyExchangeTransaction(
        TransactionId id,
        Account account,
        DateTimeOffset operationDate,
        TransactionSource source,
        CurrencyCode sourceCurrency,
        decimal sourceAmount,
        CurrencyCode targetCurrency,
        decimal targetAmount)
        : base(id, account, operationDate, source)
    {
        ValidateCurrency(sourceCurrency, "Source currency");
        ValidateCurrency(targetCurrency, "Target currency");
        if (sourceCurrency == targetCurrency)
            throw new DomainValidationException("Source and target currencies must be different.");

        ValidatePositiveAmount("Source amount", sourceAmount);
        ValidatePositiveAmount("Target amount", targetAmount);

        SourceCurrency = sourceCurrency;
        SourceAmount = sourceAmount;
        TargetCurrency = targetCurrency;
        TargetAmount = targetAmount;
    }

    public CurrencyCode SourceCurrency { get; }

    public decimal SourceAmount { get; }

    public CurrencyCode TargetCurrency { get; }

    public decimal TargetAmount { get; }
}
