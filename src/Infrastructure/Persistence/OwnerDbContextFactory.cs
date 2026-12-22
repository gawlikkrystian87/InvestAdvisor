using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace InvestAdvisor.Infrastructure.Persistence;

public sealed class OwnerDbContextFactory : IDesignTimeDbContextFactory<OwnerDbContext>
{
    public OwnerDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<OwnerDbContext>()
            .UseNpgsql("Host=localhost;Database=investadvisor;Username=design")
            .Options;

        return new OwnerDbContext(options);
    }
}
