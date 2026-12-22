using InvestAdvisor.Domain.Accounts;
using InvestAdvisor.Domain.Instruments;

namespace InvestAdvisor.Domain.Transactions;

public sealed class DividendTransaction : Transaction
{
    public DividendTransaction(
        TransactionId id,
        Account account,
        DateTimeOffset operationDate,
        TransactionSource source,
        Instrument instrument,
        decimal amount,
        CurrencyCode currency)
        : base(id, account, operationDate, source)
    {
        if (instrument is null)
            throw new DomainValidationException("Dividend instrument must be provided.");

        ValidatePositiveAmount("Dividend amount", amount);
        ValidateCurrency(currency, "Dividend currency");

        Instrument = instrument;
        Amount = amount;
        Currency = currency;
    }

    public Instrument Instrument { get; }

    public decimal Amount { get; }

    public CurrencyCode Currency { get; }
}
