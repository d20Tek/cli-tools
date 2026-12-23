using D20Tek.NuGet.Portfolio;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Collections;

[TestClass]
[DoNotParallelize]
public class CollectionE2ETests
{
    [TestMethod]
    public async Task Run_WithDefaultArgs()
    {
        // arrange
        using var file = new TempDatabaseFile();
        var previous = Environment.GetEnvironmentVariable(DatabaseLocation.OverrideVariable);
        Environment.SetEnvironmentVariable(DatabaseLocation.OverrideVariable, file.FilePath);

        try
        {
            // act
            var result = await CommandAppE2ERunner.RunAsync(
                Program.Main, ["collection", "add", "--name", "E2E Test Collection"]);

            // assert
            Assert.IsNotNull(result);
            Assert.AreEqual(Globals.S_OK, result.ExitCode);
            Assert.Contains("Success:", result.Output);
            Assert.Contains("'E2E Test Collection'", result.Output);
            Assert.IsTrue(File.Exists(file.FilePath));
        }
        finally
        {
            Environment.SetEnvironmentVariable(DatabaseLocation.OverrideVariable, previous);
        }
    }
}
