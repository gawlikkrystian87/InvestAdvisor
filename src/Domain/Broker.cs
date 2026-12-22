namespace InvestAdvisor.Domain;

public sealed class Broker
{
    public Broker(BrokerId id, string name, string? accountNumberLabel = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainValidationException("Broker name must not be empty.");

        Id = id;
        Name = name.Trim();
        AccountNumberLabel = string.IsNullOrWhiteSpace(accountNumberLabel)
            ? null
            : accountNumberLabel.Trim();
    }

    public BrokerId Id { get; }

    public string Name { get; }

    public string? AccountNumberLabel { get; }
}
