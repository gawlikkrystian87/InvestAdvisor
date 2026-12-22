using InvestAdvisor.Domain.Accounts;
using InvestAdvisor.Domain.Instruments;

namespace InvestAdvisor.Domain.Transactions;

public sealed class SaleTransaction : Transaction
{
    public SaleTransaction(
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
            throw new DomainValidationException("Sale instrument must be provided.");

        ValidatePositiveAmount("Sale quantity", quantity);
        ValidatePositiveAmount("Sale unit price", unitPrice);
        ValidateAmount("Sale fee", fee);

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
