using D20Tek.NuGet.Portfolio.Features;
using D20Tek.NuGet.Portfolio.Features.Dashboard;

namespace D20Tek.NuGet.Portfolio.Configuration;

internal sealed class AppConfiguration : ICommandConfiguration
{
    public void Configure(IConfigurator config)
    {
        config.CaseSensitivity(CaseSensitivity.None)
              .SetApplicationName("nu-port")
              .SetApplicationVersion(Globals.AppVersion)
              .ValidateExamples();

        config.AddCommand<InteractiveCommand>("start")
              .WithDescription("Starts an interactive prompt for managing your NuGet Portfolio.")
              .WithExample(["start"]);

        config.AddCommand<DashboardCommand>("dashboard")
              .WithAlias("dash")
              .WithDescription("Shows the portfolio: totals, daily and weekly gains, trends, and top gainers.")
              .WithExample(["dashboard"])
              .WithExample(["dash", "--sort", "change", "--top", "0"])
              .WithExample(["dash", "--sort", "name", "--top", "0"])
              .WithExample(["dash", "--collection-id", "1", "--date", "2026-12-24"]);
    }
}
