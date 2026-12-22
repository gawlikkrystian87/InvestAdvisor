using System.Reflection;
using Microsoft.EntityFrameworkCore;

namespace InvestAdvisor.Infrastructure.Persistence;

public static class DatabaseInitialization
{
    public static async Task ApplyMigrationsAsync(
        OwnerDbContext dbContext,
        CancellationToken cancellationToken)
    {
        if (!dbContext.Database.IsNpgsql())
        {
            await dbContext.Database.EnsureCreatedAsync(cancellationToken);
            return;
        }

        var migrations = dbContext.Database.GetMigrations().ToArray();
        if (migrations.Length > 0 && await HasLegacyOwnerSchemaAsync(dbContext, cancellationToken))
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                """
                CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
                    "MigrationId" character varying(150) NOT NULL,
                    "ProductVersion" character varying(32) NOT NULL,
                    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
                )
                """,
                cancellationToken);
            await dbContext.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
                VALUES ({0}, {1})
                ON CONFLICT ("MigrationId") DO NOTHING
                """,
                [
                    migrations[0],
                    typeof(DbContext).Assembly
                        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
                        .InformationalVersion.Split('+')[0]
                        ?? throw new InvalidOperationException("The EF Core product version is unavailable.")
                ],
                cancellationToken);
        }

        await dbContext.Database.MigrateAsync(cancellationToken);
    }

    private static async Task<bool> HasLegacyOwnerSchemaAsync(
        OwnerDbContext dbContext,
        CancellationToken cancellationToken)
    {
        await dbContext.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await using var command = dbContext.Database.GetDbConnection().CreateCommand();
            command.CommandText = "SELECT to_regclass('public.\"AspNetUsers\"') IS NOT NULL";
            return (bool)(await command.ExecuteScalarAsync(cancellationToken) ?? false);
        }
        finally
        {
            await dbContext.Database.CloseConnectionAsync();
        }
    }
}
