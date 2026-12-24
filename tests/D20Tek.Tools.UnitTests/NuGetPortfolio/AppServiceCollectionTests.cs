using D20Tek.NuGet.Portfolio;
using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Features.Schedule;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.NuGet.Portfolio.Services;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;
using D20Tek.Tools.Common.Services;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio;

[TestClass]
public class AppServiceCollectionTests
{
    [TestMethod]
    public void Initialize_RegistersServices()
    {
        // arrange
        using var file = new TempDatabaseFile();

        // act
        var services = AppServiceCollection.Initialize(file.ConnectionString);

        // assert
        using var provider = services.BuildServiceProvider();
        Assert.IsNotNull(services.FirstOrDefault(s => s.ServiceType == typeof(AppDbContext)));
        Assert.IsNotNull(services.FirstOrDefault(s => s.ServiceType == typeof(ILoggerFactory)));
        Assert.IsNotNull(services.FirstOrDefault(s => s.ServiceType == typeof(INuGetSearchClient)));
        Assert.IsNotNull(provider.GetService<INuGetSearchClient>());
        Assert.IsInstanceOfType<FileSystemAdapter>(provider.GetService<IFileSystemAdapter>());
        Assert.IsInstanceOfType<ProcessRunner>(provider.GetService<IProcessRunner>());
        Assert.IsNotNull(provider.GetService<ScheduleHost>());
        Assert.IsNotNull(provider.GetService<ISnapshotScheduler>());
        Assert.IsTrue(File.Exists(file.FilePath));
    }

    [TestMethod]
    public void Initialize_ConfiguresLoggingForWarningsOnly()
    {
        // arrange
        using var file = new TempDatabaseFile();

        // act
        var services = AppServiceCollection.Initialize(file.ConnectionString);

        // assert
        using var provider = services.BuildServiceProvider();
        var logger = provider.GetRequiredService<ILogger<AppServiceCollectionTests>>();
        Assert.IsFalse(logger.IsEnabled(LogLevel.Information));
        Assert.IsTrue(logger.IsEnabled(LogLevel.Warning));
    }
}
