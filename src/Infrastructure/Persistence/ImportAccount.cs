namespace InvestAdvisor.Infrastructure.Persistence;

public enum ImportAccountKind
{
    OrdinaryBrokerage,
    Ike,
    Ikze,
    Oki
}

public sealed class ImportAccount
{
    public Guid Id { get; set; }

    public required string OwnerUserId { get; set; }

    public required string Name { get; set; }

    public ImportAccountKind Kind { get; set; }

    public Guid BrokerId { get; set; }

    public required string BrokerName { get; set; }

    public string? BrokerAccountNumberLabel { get; set; }

    public string? AccountNumberLabel { get; set; }

    public int BaseCurrency { get; set; }

    public bool IsActive { get; set; } = true;
}
