using D20Tek.NuGet.Portfolio.Configuration;
using D20Tek.NuGet.Portfolio.Features.Schedule;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.Tools.Common.Services;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

internal static class CommandAppContextFactory
{
    public static readonly ScheduleHost TestHost =
        new(Path.Combine(Path.GetTempPath(), "nu-port-tool", "nu-port.exe"),
            "config",
            "temp",
            null,
            null,
            null,
            TimeZoneInfo.Utc);

    public static CommandAppTestContext CreateWithMemoryDb(
        AppDbContext? dbContext = null,
        IFileSystemAdapter? files = null,
        ISnapshotScheduler? scheduler = null,
        ScheduleHost? host = null) =>
        new CommandAppTestContext().ToIdentity()
            .Iter(c => c.Configure(ConfigureCommands))
            .Iter(c => c.Registrar.WithLifetimes()
                                  .RegisterSingleton<AppDbContext>(dbContext ?? InMemoryDbContext.Create()))
            .Iter(c => c.Registrar.WithLifetimes()
                                  .RegisterSingleton<IFileSystemAdapter>(files ?? new FakeFileSystemAdapter()))
            .Iter(c => c.Registrar.WithLifetimes()
                                  .RegisterSingleton<ISnapshotScheduler>(scheduler ?? new FakeSnapshotScheduler()))
            .Iter(c => c.Registrar.WithLifetimes().RegisterSingleton(host ?? TestHost));

    private static void ConfigureCommands(this IConfigurator config) =>
        config.ApplyConfiguration(new AppConfiguration())
              .ApplyConfiguration(new CollectionCommandConfiguration())
              .ApplyConfiguration(new TrackedPackageCommandConfiguration())
              .ApplyConfiguration(new PackageDownloadsConfiguration())
              .ApplyConfiguration(new SnapshotsCommandConfiguration())
              .ApplyConfiguration(new ScheduleCommandConfiguration());
}
