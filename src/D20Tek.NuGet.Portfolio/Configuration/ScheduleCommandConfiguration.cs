using D20Tek.NuGet.Portfolio.Features.Schedule;

namespace D20Tek.NuGet.Portfolio.Configuration;

internal sealed class ScheduleCommandConfiguration : ICommandConfiguration
{
    public void Configure(IConfigurator config)
    {
        config.AddBranch("schedule", bc =>
        {
            bc.SetDescription("Installs, checks, or removes the daily snapshot schedule.");

            bc.AddCommand<InstallScheduleCommand>("install")
              .WithAlias("i")
              .WithDescription("Schedules 'snapshot add --all --quiet' to run every day.")
              .WithExample(["schedule", "install"])
              .WithExample(["schedule", "install", "--time", "18:30"]);

            bc.AddCommand<ScheduleStatusCommand>("status")
              .WithAlias("st")
              .WithDescription("Shows whether the daily snapshot is scheduled, its next run, and the recent runs.")
              .WithExample(["schedule", "status"]);

            bc.AddCommand<RemoveScheduleCommand>("remove")
              .WithAlias("rm")
              .WithDescription("Removes the daily snapshot schedule.")
              .WithExample(["schedule", "remove"]);
        })
        .WithAlias("sch");
    }
}
