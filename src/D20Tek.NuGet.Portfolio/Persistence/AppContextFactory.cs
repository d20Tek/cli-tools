using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Logging.Abstractions;
using System.Diagnostics.CodeAnalysis;

namespace D20Tek.NuGet.Portfolio.Persistence;

internal sealed class AppContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    private readonly string _connection;

    public AppContextFactory(string connection) => _connection = connection;

    [ExcludeFromCodeCoverage]
    public AppContextFactory() => _connection = DatabaseLocation.GetConnectionString();

    public AppDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(_connection)
                .Options,
            new NullLogger<AppDbContext>());
}
