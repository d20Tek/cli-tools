using D20Tek.NuGet.Portfolio.Domain;

namespace D20Tek.NuGet.Portfolio.Features.TrackedPackages;

internal sealed class PackageTableBuilder
{
    private readonly Table _table;

    private PackageTableBuilder() =>
        _table = new Table().Border(TableBorder.Rounded);

    public static PackageTableBuilder Create() => new();

    public PackageTableBuilder WithHeader() =>
        _table.AddColumns(
                new TableColumn("Id").Centered().Width(5),
                new TableColumn("Package Id").Width(50),
                new TableColumn("Owner").Width(20),
                new TableColumn("Collections").Width(40))
              .Pipe(_ => this);

    public PackageTableBuilder WithRows(TrackedPackageEntity[] packages) =>
        (packages.Length == 0).ToIdentity()
                   .Iter(x => x.IfTrueOrElse(
                            () => _table.AddRow("", "No packages exist... please add some."),
                            () => packages.ForEach(p => _table.AddRow(
                                    p.Id.ToString(),
                                    p.PackageId,
                                    p.Owner is null ? "[grey]-[/]" : Markup.Escape(p.Owner),
                                    CollectionNames(p)))))
                   .Pipe(_ => this);

    private static string CollectionNames(TrackedPackageEntity package) =>
        package.Collections.Count == 0
            ? "[grey](none)[/]"
            : Markup.Escape(string.Join(", ", package.Collections.Select(c => c.Collection.Name).Order()));

    public Table Build() => _table;
}
