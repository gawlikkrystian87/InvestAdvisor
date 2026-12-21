using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace InvestAdvisor.Infrastructure.Persistence;

public sealed class OwnerDbContext(DbContextOptions<OwnerDbContext> options)
    : IdentityDbContext<OwnerUser>(options)
{
    public DbSet<OwnerSession> Sessions => Set<OwnerSession>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<OwnerSession>(entity =>
        {
            entity.ToTable("owner_sessions");
            entity.HasKey(session => session.Id);
            entity.Property(session => session.Id).HasMaxLength(64);
            entity.Property(session => session.Subject).HasMaxLength(450);
            entity.Property(session => session.Ticket).IsRequired();
            entity.Property(session => session.ExpiresAtUtc).IsRequired();
            entity.HasIndex(session => session.ExpiresAtUtc);
        });
    }
}
