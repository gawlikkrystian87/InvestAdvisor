using InvestAdvisor.Domain.Accounts;
using InvestAdvisor.Domain.Instruments;

namespace InvestAdvisor.Domain.Transactions;

public sealed class PurchaseTransaction : Transaction
{
    public PurchaseTransaction(
        TransactionId id,
        Account account,
        DateTimeOffset operationDate,
        TransactionSource source,
        Instrument instrument,
        decimal quantity,
        decimal unitPrice,
        decimal fee)
        : base(id, account, operationDate, source)
    {
        if (instrument is null)
            throw new DomainValidationException("Purchase instrument must be provided.");

        ValidatePositiveAmount("Purchase quantity", quantity);
        ValidatePositiveAmount("Purchase unit price", unitPrice);
        ValidateAmount("Purchase fee", fee);

        Instrument = instrument;
        Quantity = quantity;
        UnitPrice = unitPrice;
        Fee = fee;
    }

    public Instrument Instrument { get; }

    public decimal Quantity { get; }

    public decimal UnitPrice { get; }

    public decimal Fee { get; }
}
