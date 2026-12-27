using D20Tek.NuGet.Portfolio;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;
using System.Reflection;
using System.Reflection.Emit;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio;

[TestClass]
public class GlobalsTests
{
    [TestMethod]
    public void AppVersion_ReadsAssemblyVersionWithoutCommitSuffix()
    {
        // arrange
        var expected = typeof(Globals).Assembly
                                      .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!
                                      .InformationalVersion.Split('+')[0];

        // act
        var result = Globals.AppVersion;

        // assert
        Assert.AreEqual(expected, result);
        Assert.DoesNotContain("+", result);
    }

    [TestMethod]
    public void GetVersion_WithoutInformationalVersion_ReturnsZeroVersion()
    {
        // arrange
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("NoVersion"), AssemblyBuilderAccess.Run);

        // act
        var result = Globals.GetVersion(assembly);

        // assert
        Assert.AreEqual("0.0.0", result);
    }

    [TestMethod]
    public async Task VersionOption_PrintsAppVersion()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb();

        // act
        var result = await context.RunAsync(["--version"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.AreEqual(Globals.AppVersion, result.Output.Trim());
    }
}
