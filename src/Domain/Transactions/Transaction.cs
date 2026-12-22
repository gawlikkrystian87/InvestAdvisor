using InvestAdvisor.Domain.Accounts;

namespace InvestAdvisor.Domain.Transactions;

public abstract class Transaction
{
    protected Transaction(
        TransactionId id,
        Account account,
        DateTimeOffset operationDate,
        TransactionSource source)
    {
        if (account is null)
            throw new DomainValidationException("Transaction account must be provided.");
        if (operationDate == default)
            throw new DomainValidationException("Transaction operation date must be provided.");
        if (source is null)
            throw new DomainValidationException("Transaction source provenance must be provided.");

        Id = id;
        Account = account;
        OperationDate = operationDate;
        Source = source;
    }

    public TransactionId Id { get; }

    public Account Account { get; }

    public DateTimeOffset OperationDate { get; }

    public TransactionSource Source { get; }

    protected static void ValidateAmount(string fieldName, decimal amount)
    {
        if (amount < 0)
            throw new DomainValidationException($"{fieldName} must not be negative.");
    }

    protected static void ValidatePositiveAmount(string fieldName, decimal amount)
    {
        if (amount <= 0)
            throw new DomainValidationException($"{fieldName} must be greater than zero.");
    }

    protected static void ValidateCurrency(CurrencyCode currency, string fieldName)
    {
        if (currency == CurrencyCode.Unknown)
            throw new DomainValidationException($"{fieldName} must not be Unknown.");
    }
}
