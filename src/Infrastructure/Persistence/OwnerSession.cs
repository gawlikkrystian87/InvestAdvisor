namespace InvestAdvisor.Infrastructure.Persistence;

public sealed class OwnerSession
{
    public required string Id { get; init; }

    public required string Subject { get; set; }

    public required byte[] Ticket { get; set; }

    public required DateTimeOffset ExpiresAtUtc { get; set; }
}
