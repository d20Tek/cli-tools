namespace D20Tek.NuGet.Portfolio.Features.Dashboard;

internal sealed record DashboardLayout(bool ShowChange, bool ShowDay, bool ShowTrend)
{
    public const int TotalWidth = 9;
    public const int DayWidth = 6;
    public const int WeekWidth = 8;
    public const int ChangeWidth = 7;
    public const int TrendWidth = 8;

    public const int MaxPackageWidth = 32;

    private const int PackageHeaderWidth = 7;

    public static DashboardLayout For(int consoleWidth, int longestPackageId)
    {
        var layout = new DashboardLayout(true, true, true);
        var packageWidth = Math.Clamp(longestPackageId, PackageHeaderWidth, MaxPackageWidth);
        if (layout.RequiredWidth(packageWidth) > consoleWidth) layout = layout with { ShowChange = false };
        if (layout.RequiredWidth(packageWidth) > consoleWidth) layout = layout with { ShowDay = false };
        if (layout.RequiredWidth(packageWidth) > consoleWidth) layout = layout with { ShowTrend = false };
        return layout;
    }

    public int RequiredWidth(int packageWidth)
    {
        int[] widths =
        [
            packageWidth,
            TotalWidth,
            WeekWidth,
            ShowDay ? DayWidth : 0,
            ShowChange ? ChangeWidth : 0,
            ShowTrend ? TrendWidth : 0
        ];
        var columns = widths.Count(w => w > 0);
        return widths.Sum() + (3 * columns) + 1;
    }
}
