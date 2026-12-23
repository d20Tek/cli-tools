using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace D20Tek.NuGet.Portfolio.Persistence;

internal static class DependencyInjection
{
    public static IServiceCollection AddDatabase(this IServiceCollection services, string connectionString) =>
        services.ToIdentity()
                .Iter(s => s.AddMemoryCache())
                .Iter(s => s.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString)
                                                                          .ConfigureWarnings(IgnoreSqliteRebuildWarning)))
                .Get();

    // SQLite table rebuilds in migrations always toggle foreign keys outside the transaction.
    private static void IgnoreSqliteRebuildWarning(WarningsConfigurationBuilder warnings) =>
        warnings.Ignore(RelationalEventId.NonTransactionalMigrationOperationWarning);
}
