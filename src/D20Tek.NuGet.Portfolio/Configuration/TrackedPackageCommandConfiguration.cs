using D20Tek.NuGet.Portfolio.Features.TrackedPackages;

namespace D20Tek.NuGet.Portfolio.Configuration;

internal sealed class TrackedPackageCommandConfiguration : ICommandConfiguration
{
    public void Configure(IConfigurator config)
    {
        config.AddBranch("package", bc =>
        {
            bc.SetDescription("Manages tracked packages and shows one package in detail.");

            bc.AddCommand<ListTrackedPackagesCommand>("list")
              .WithAlias("ls")
              .WithDescription("Lists all of your tracked packages.")
              .WithExample(["package", "list"]);

            bc.AddCommand<ShowPackageCommand>("show")
              .WithAlias("s")
              .WithDescription("Shows one package in detail: totals, daily gains, and downloads by version.")
              .WithExample(["package", "show", "--package-id", "d20tek-dicenotation"])
              .WithExample(["package", "show", "--id", "1", "--days", "30", "--date", "2026-12-24"]);

            bc.AddCommand<PackageVersionsCommand>("versions")
              .WithAlias("v")
              .WithDescription("Lists a package's versions with their totals and daily, weekly, and monthly gains.")
              .WithExample(["package", "versions", "--package-id", "d20tek-dicenotation"])
              .WithExample(["package", "versions", "--id", "1", "--sort", "version", "--top", "0"]);

            bc.AddCommand<AddTrackedPackageCommand>("add")
              .WithAlias("a")
              .WithAlias("+")
              .WithDescription("Adds a new package that we are tracking, optionally adding it to a collection.")
              .WithExample(["package", "add", "--package-id", "Test.Package.Id", "--collection-id", "1"]);

            bc.AddCommand<EditTrackedPackageCommand>("edit")
              .WithAlias("ed")
              .WithAlias("e")
              .WithDescription("Edits an existing tracked package.")
              .WithExample(["package", "edit", "--id", "123", "--package-id", "Test.Package.Id"]);

            bc.AddCommand<DeleteTrackedPackageCommand>("delete")
              .WithAlias("del")
              .WithAlias("d")
              .WithDescription("Deletes a tracked package by its numeric id.")
              .WithExample(["package", "delete", "--id", "123"]);

            bc.AddCommand<ImportPackagesCommand>("import")
              .WithAlias("imp")
              .WithDescription("Tracks all of an owner's nuget.org packages, optionally adding them to a collection.")
              .WithExample(["package", "import", "--owner", "DarthPedro", "--collection-id", "1"]);
        })
        .WithAlias("pack")
        .WithAlias("p");
    }
}
