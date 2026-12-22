using InvestAdvisor.Domain;
using InvestAdvisor.Domain.Accounts;
using InvestAdvisor.Domain.Instruments;
using InvestAdvisor.Domain.Transactions;

namespace InvestAdvisor.Domain.Tests;

public sealed class DomainModelTests
{
    [Fact]
    public void Supported_account_types_share_normalized_account_contract()
    {
        var broker = CreateBroker();
        var accounts = new Account[]
        {
            new OrdinaryBrokerageAccount(new AccountId(Guid.NewGuid()), broker, CurrencyCode.PLN),
            new IkeAccount(new AccountId(Guid.NewGuid()), broker, CurrencyCode.PLN),
            new IkzeAccount(new AccountId(Guid.NewGuid()), broker, CurrencyCode.PLN),
            new OkiAccount(new AccountId(Guid.NewGuid()), broker, CurrencyCode.PLN)
        };

        Assert.All(accounts, account =>
        {
            Assert.Same(broker, account.Broker);
            Assert.Equal(CurrencyCode.PLN, account.BaseCurrency);
        });
    }

    [Fact]
    public void Transaction_requires_structured_source_provenance()
    {
        var account = CreateAccount();

        var exception = Assert.Throws<DomainValidationException>(() =>
            new TransactionSource(SourceKind.Unknown, "", default));

        Assert.Contains("source kind", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(account);
    }

    [Fact]
    public void Typed_operation_types_can_be_created_for_supported_operations()
    {
        var account = CreateAccount();
        var instrument = CreateInstrument();
        var source = CreateSource();
        var date = new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.FromHours(1));

        var operations = new Transaction[]
        {
            new PurchaseTransaction(new TransactionId(Guid.NewGuid()), account, date, source, instrument, 10m, 100m, 5m),
            new SaleTransaction(new TransactionId(Guid.NewGuid()), account, date, source, instrument, 5m, 120m, 5m),
            new DividendTransaction(new TransactionId(Guid.NewGuid()), account, date, source, instrument, 25m, CurrencyCode.PLN),
            new ContributionTransaction(new TransactionId(Guid.NewGuid()), account, date, source, 1000m, CurrencyCode.PLN),
            new WithdrawalTransaction(new TransactionId(Guid.NewGuid()), account, date, source, 200m, CurrencyCode.PLN),
            new FeeTransaction(new TransactionId(Guid.NewGuid()), account, date, source, 10m, CurrencyCode.PLN),
            new InterestTransaction(new TransactionId(Guid.NewGuid()), account, date, source, 3m, CurrencyCode.PLN),
            new CurrencyExchangeTransaction(new TransactionId(Guid.NewGuid()), account, date, source, CurrencyCode.PLN, 400m, CurrencyCode.EUR, 90m)
        };

        Assert.Equal(8, operations.Length);
        Assert.All(operations, operation =>
        {
            Assert.Same(account, operation.Account);
            Assert.Same(source, operation.Source);
        });
    }

    [Fact]
    public void Purchase_rejects_non_positive_quantity()
    {
        var exception = Assert.Throws<DomainValidationException>(() =>
            new PurchaseTransaction(
                new TransactionId(Guid.NewGuid()),
                CreateAccount(),
                DateTimeOffset.UtcNow,
                CreateSource(),
                CreateInstrument(),
                0m,
                100m,
                0m));

        Assert.Contains("quantity", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Currency_exchange_rejects_same_currency()
    {
        var exception = Assert.Throws<DomainValidationException>(() =>
            new CurrencyExchangeTransaction(
                new TransactionId(Guid.NewGuid()),
                CreateAccount(),
                DateTimeOffset.UtcNow,
                CreateSource(),
                CurrencyCode.PLN,
                100m,
                CurrencyCode.PLN,
                100m));

        Assert.Contains("different", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static Broker CreateBroker() =>
        new(new BrokerId(Guid.NewGuid()), "Example Broker", "Brokerage");

    private static OrdinaryBrokerageAccount CreateAccount() =>
        new(
            new AccountId(Guid.NewGuid()),
            CreateBroker(),
            CurrencyCode.PLN,
            "Main account");

    private static Instrument CreateInstrument() =>
        new(
            new InstrumentId(Guid.NewGuid()),
            InstrumentType.Stock,
            CurrencyCode.PLN,
            "Example Stock",
            "EXAMPLE");

    private static TransactionSource CreateSource() =>
        new(SourceKind.File, "example-import.csv", DateTimeOffset.UtcNow);
}
