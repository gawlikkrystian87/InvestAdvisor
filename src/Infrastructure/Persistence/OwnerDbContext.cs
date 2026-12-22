using InvestAdvisor.Application.Imports;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace InvestAdvisor.Infrastructure.Persistence;

public sealed class OwnerDbContext(DbContextOptions<OwnerDbContext> options)
    : IdentityDbContext<OwnerUser>(options)
{
    public DbSet<OwnerSession> Sessions => Set<OwnerSession>();

    public DbSet<ImportAccount> ImportAccounts => Set<ImportAccount>();

    public DbSet<ImportJob> ImportJobs => Set<ImportJob>();

    public DbSet<ImportedTransaction> ImportedTransactions => Set<ImportedTransaction>();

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

        builder.Entity<ImportAccount>(entity =>
        {
            entity.ToTable("accounts");
            entity.HasKey(account => account.Id);
            entity.Property(account => account.OwnerUserId).HasMaxLength(450).IsRequired();
            entity.Property(account => account.Name).HasMaxLength(160).IsRequired();
            entity.Property(account => account.Kind).HasConversion<string>().HasMaxLength(32);
            entity.Property(account => account.BrokerName).HasMaxLength(100).IsRequired();
            entity.Property(account => account.BrokerAccountNumberLabel).HasMaxLength(100);
            entity.Property(account => account.AccountNumberLabel).HasMaxLength(100);
            entity.Property(account => account.BaseCurrency).IsRequired();
            entity.HasIndex(account => new { account.OwnerUserId, account.IsActive });
            entity.HasOne<OwnerUser>()
                .WithMany()
                .HasForeignKey(account => account.OwnerUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ImportJob>(entity =>
        {
            entity.ToTable("import_jobs");
            entity.HasKey(job => job.Id);
            entity.Property(job => job.OwnerUserId).HasMaxLength(450).IsRequired();
            entity.Property(job => job.FileExtension).HasMaxLength(8).IsRequired();
            entity.Property(job => job.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(job => job.TransactionsJson).HasColumnType("jsonb");
            entity.Property(job => job.DiagnosticsJson).HasColumnType("jsonb");
            entity.Property(job => job.FileContents).HasColumnType("bytea");
            entity.HasIndex(job => new { job.Status, job.CreatedAtUtc });
            entity.HasIndex(job => new { job.Status, job.PreviewExpiresAtUtc });
            entity.HasOne<OwnerUser>()
                .WithMany()
                .HasForeignKey(job => job.OwnerUserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<ImportAccount>()
                .WithMany()
                .HasForeignKey(job => job.AccountId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ImportedTransaction>(entity =>
        {
            entity.ToTable("transactions");
            entity.HasKey(transaction => transaction.Id);
            entity.Property(transaction => transaction.Type).HasMaxLength(32).IsRequired();
            entity.Property(transaction => transaction.OperationDateUtc)
                .HasColumnType("timestamp with time zone");
            entity.Property(transaction => transaction.SourceObservedAtUtc)
                .HasColumnType("timestamp with time zone");
            entity.Property(transaction => transaction.SourceReference).HasMaxLength(256).IsRequired();
            entity.Property(transaction => transaction.InstrumentName).HasMaxLength(200);
            entity.Property(transaction => transaction.InstrumentTicker).HasMaxLength(64);
            entity.Property(transaction => transaction.Quantity).HasColumnType("numeric");
            entity.Property(transaction => transaction.UnitPrice).HasColumnType("numeric");
            entity.Property(transaction => transaction.Fee).HasColumnType("numeric");
            entity.Property(transaction => transaction.Amount).HasColumnType("numeric");
            entity.Property(transaction => transaction.SourceAmount).HasColumnType("numeric");
            entity.Property(transaction => transaction.TargetAmount).HasColumnType("numeric");
            entity.HasIndex(transaction => new { transaction.AccountId, transaction.OperationDateUtc });
            entity.HasOne<ImportAccount>()
                .WithMany()
                .HasForeignKey(transaction => transaction.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<ImportJob>()
                .WithMany()
                .HasForeignKey(transaction => transaction.ImportJobId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
