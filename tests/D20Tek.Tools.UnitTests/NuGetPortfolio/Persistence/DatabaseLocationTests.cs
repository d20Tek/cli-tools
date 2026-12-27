using D20Tek.NuGet.Portfolio.Persistence;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Persistence;

[TestClass]
public class DatabaseLocationTests
{
    [TestMethod]
    public void GetConnectionString_WithoutOverride_ReturnsLocalAppDataPath()
    {
        // arrange
        var localAppData = CreateTempFolderPath();

        try
        {
            // act
            var result = DatabaseLocation.GetConnectionString(_ => null, localAppData);

            // assert
            var expected = Path.Combine(localAppData, "d20Tek", "nu-port", "nu-port.db");
            Assert.AreEqual($"Data Source={expected}", result);
            Assert.IsTrue(Directory.Exists(Path.GetDirectoryName(expected)));
        }
        finally
        {
            Directory.Delete(localAppData, true);
        }
    }

    [TestMethod]
    public void GetConnectionString_WithBlankOverride_ReturnsLocalAppDataPath()
    {
        // arrange
        var localAppData = CreateTempFolderPath();

        try
        {
            // act
            var result = DatabaseLocation.GetConnectionString(_ => "  ", localAppData);

            // assert
            var expected = Path.Combine(localAppData, "d20Tek", "nu-port", "nu-port.db");
            Assert.AreEqual($"Data Source={expected}", result);
        }
        finally
        {
            Directory.Delete(localAppData, true);
        }
    }

    [TestMethod]
    [ExcludeFromCodeCoverage]
    public void GetConnectionString_WithOverride_ReturnsOverridePath()
    {
        // arrange
        var folder = CreateTempFolderPath();
        var overridePath = Path.Combine(folder, "custom", "portfolio.db");
        string? requested = null;

        try
        {
            // act
            var result = DatabaseLocation.GetConnectionString(
                name => (requested = name) == DatabaseLocation.OverrideVariable ? overridePath : null,
                "unused");

            // assert
            Assert.AreEqual("NU_PORT_DB", requested);
            Assert.AreEqual($"Data Source={overridePath}", result);
            Assert.IsTrue(Directory.Exists(Path.Combine(folder, "custom")));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    private static string CreateTempFolderPath() =>
        Path.Combine(Path.GetTempPath(), $"nu-port-test-{Guid.NewGuid()}");
}
