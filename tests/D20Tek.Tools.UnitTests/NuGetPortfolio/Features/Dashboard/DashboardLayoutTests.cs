using D20Tek.NuGet.Portfolio.Features.Dashboard;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Dashboard;

[TestClass]
public class DashboardLayoutTests
{
    [TestMethod]
    [DataRow(120, 20, true, true, true)]
    [DataRow(80, 32, false, true, true)]
    [DataRow(80, 47, false, true, true)]
    [DataRow(70, 32, false, false, true)]
    [DataRow(50, 32, false, false, false)]
    [DataRow(60, 3, false, true, true)]
    public void For_WithConsoleWidth_DropsColumnsInOrderUntilTableFits(
        int width,
        int longestPackageId,
        bool showChange,
        bool showDay,
        bool showTrend)
    {
        // arrange

        // act
        var result = DashboardLayout.For(width, longestPackageId);

        // assert
        Assert.AreEqual(new DashboardLayout(showChange, showDay, showTrend), result);
    }

    [TestMethod]
    public void RequiredWidth_WithAllColumns_AddsBordersAndPadding()
    {
        // arrange
        var layout = new DashboardLayout(true, true, true);

        // act
        var result = layout.RequiredWidth(32);

        // assert
        Assert.AreEqual(32 + 9 + 6 + 8 + 7 + 8 + (3 * 6) + 1, result);
    }

    [TestMethod]
    public void RequiredWidth_WithOptionalColumnsHidden_CountsOnlyShownColumns()
    {
        // arrange
        var layout = new DashboardLayout(false, false, false);

        // act
        var result = layout.RequiredWidth(10);

        // assert
        Assert.AreEqual(10 + 9 + 8 + (3 * 3) + 1, result);
    }

    [TestMethod]
    public void With_ChangesAllProperties()
    {
        // arrange
        var layout = new DashboardLayout(true, true, true);

        // act
        var result = layout with { ShowChange = false, ShowDay = false, ShowTrend = false };

        // assert
        Assert.AreNotSame(layout, result);
        Assert.AreEqual(new DashboardLayout(false, false, false), result);
        Assert.AreNotEqual(layout, result);
    }
}
