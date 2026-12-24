using D20Tek.NuGet.Portfolio.Features.Export;
using D20Tek.NuGet.Portfolio.Features.Snapshots;

namespace D20Tek.NuGet.Portfolio.Configuration;

internal sealed class SnapshotsCommandConfiguration : ICommandConfiguration
{
    public void Configure(IConfigurator config)
    {
        config.AddBranch("snapshot", bc =>
        {
            bc.SetDescription("Saves, views, and exports daily download snapshots.");

            bc.AddCommand<AddSnapshotCommand>("add")
              .WithAlias("a")
              .WithAlias("+")
              .WithDescription("Saves today's download snapshot for a collection, or for every package with --all.")
              .WithExample(["snapshot", "add", "--collection-id", "1"])
              .WithExample(["snapshot", "add", "--all", "--quiet"]);

            bc.AddCommand<DeleteSnapshotsCommand>("delete")
              .WithAlias("del")
              .WithAlias("d")
              .WithDescription("Deletes a download snapshot for a collection for a specified date.")
              .WithExample(["snapshot", "delete", "--collection-id", "1", "--date", "7/4/2025"]);

            bc.AddCommand<ListTodayByCollectionCommand>("today")
              .WithAlias("t")
              .WithDescription("Lists the package snapshots for all packages in a collection today.")
              .WithExample(["snapshot", "today", "--collection-id", "1"]);

            bc.AddCommand<WeekTrendCommand>("week")
              .WithAlias("w")
              .WithDescription("Shows download totals, gains, change, and trend for the week ending today or --date.")
              .WithExample(["snapshot", "week", "--collection-id", "1"])
              .WithExample(["snapshot", "week", "--all", "--date", "2026-12-24"]);

            bc.AddCommand<MonthTrendCommand>("month")
              .WithAlias("m")
              .WithDescription("Shows download totals, gains, change, and trend for the month ending today or --date.")
              .WithExample(["snapshot", "month", "--collection-id", "1"])
              .WithExample(["snapshot", "month", "--all"]);

            bc.AddCommand<YearTrendCommand>("year")
              .WithAlias("y")
              .WithDescription("Shows download totals, gains, change, and trend for the year ending today or --date.")
              .WithExample(["snapshot", "year", "--collection-id", "1"])
              .WithExample(["snapshot", "year", "--all"]);

            bc.AddCommand<ExportSnapshotsCommand>("export")
              .WithAlias("x")
              .WithDescription("Exports download history to a CSV or JSON file.")
              .WithExample(["snapshot", "export", "--all", "--output", "downloads.csv"])
              .WithExample(["snapshot", "export", "-c", "1", "-o", "versions.json", "--versions", "--force"])
              .WithExample(["snapshot", "export", "--all", "-o", "dec.csv", "--from", "2026-12-01"]);
        })
        .WithAlias("snap")
        .WithAlias("s");
    }
}
