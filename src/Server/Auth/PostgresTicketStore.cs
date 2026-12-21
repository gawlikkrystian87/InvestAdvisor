using InvestAdvisor.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace InvestAdvisor.Server.Auth;

public sealed class PostgresTicketStore(IServiceScopeFactory scopeFactory) : ITicketStore
{
    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OwnerDbContext>();
        var key = Guid.NewGuid().ToString("N");
        var expiresAt = ticket.Properties.ExpiresUtc ?? DateTimeOffset.UtcNow.AddHours(8);
        var subject = ticket.Principal.Identity?.Name ?? string.Empty;

        dbContext.Sessions.Add(new OwnerSession
        {
            Id = key,
            Subject = subject,
            Ticket = TicketSerializer.Default.Serialize(ticket),
            ExpiresAtUtc = expiresAt
        });

        await dbContext.SaveChangesAsync();
        await RemoveExpiredAsync();
        return key;
    }

    public async Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OwnerDbContext>();
        var session = await dbContext.Sessions.FindAsync(key);
        if (session is null)
        {
            return;
        }

        session.Ticket = TicketSerializer.Default.Serialize(ticket);
        session.ExpiresAtUtc = ticket.Properties.ExpiresUtc ?? DateTimeOffset.UtcNow.AddHours(8);
        session.Subject = ticket.Principal.Identity?.Name ?? string.Empty;
        await dbContext.SaveChangesAsync();
    }

    public async Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OwnerDbContext>();
        var session = await dbContext.Sessions.FindAsync(key);
        if (session is null)
        {
            return null;
        }

        if (session.ExpiresAtUtc <= DateTimeOffset.UtcNow)
        {
            dbContext.Sessions.Remove(session);
            await dbContext.SaveChangesAsync();
            return null;
        }

        return TicketSerializer.Default.Deserialize(session.Ticket);
    }

    public async Task RemoveAsync(string key)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OwnerDbContext>();
        var session = await dbContext.Sessions.FindAsync(key);
        if (session is null)
        {
            return;
        }

        dbContext.Sessions.Remove(session);
        await dbContext.SaveChangesAsync();
    }

    public async Task RemoveAllAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OwnerDbContext>();
        await dbContext.Sessions.ExecuteDeleteAsync(cancellationToken);
    }

    private async Task RemoveExpiredAsync()
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OwnerDbContext>();
        await dbContext.Sessions
            .Where(session => session.ExpiresAtUtc <= DateTimeOffset.UtcNow)
            .ExecuteDeleteAsync();
    }
}
