using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Features.Snapshots;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.Tools.Common.Services;

namespace D20Tek.NuGet.Portfolio.Features.Export;

internal sealed class ExportSnapshotsCommand(IAnsiConsole console, AppDbContext dbContext, IFileSystemAdapter files) :
    Command<ExportSnapshotsCommand.Settings>
{
    public sealed class Settings : CommandSettings
    {
        [CommandOption("-c|--collection-id")]
        [Description("The numeric id of the collection to export.")]
        public int? CollectionId { get; set; }

        [CommandOption("-a|--all")]
        [Description("Export every tracked package, whether or not it is in a collection.")]
        public bool All { get; set; }

        [CommandOption("-o|--output")]
        [Description("The file to write. Its extension (.csv or .json) sets the format unless --format is used.")]
        public string? Output { get; set; }

        [CommandOption("-f|--format")]
        [Description("The file format: csv or json.")]
        public ExportFormat? Format { get; set; }

        [CommandOption("--versions")]
        [Description("Export downloads by version instead of package totals.")]
        public bool Versions { get; set; }

        [CommandOption("--from")]
        [Description("The first day to export. Defaults to the earliest snapshot.")]
        public DateOnly? From { get; set; }

        [CommandOption("--to")]
        [Description("The last day to export. Defaults to the latest snapshot.")]
        public DateOnly? To { get; set; }

        [CommandOption("--force")]
        [Description("Overwrite the output file if it already exists.")]
        public bool Force { get; set; }

        private const string DateRangeReversed = "--from must be on or before --to.";

        public override ValidationResult Validate() =>
            (Output, From, To) switch
            {
                (null or "", _, _) => ValidationResult.Error("--output is required."),
                (_, DateOnly from, DateOnly to) when from > to => ValidationResult.Error(DateRangeReversed),
                _ => ValidationResult.Success()
            };
    }

    private sealed record ExportSummary(int Rows, int Packages, string Path);

    private readonly IAnsiConsole _console = console;
    private readonly AppDbContext _dbContext = dbContext;
    private readonly IFileSystemAdapter _files = files;

    public override int Execute(CommandContext context, Settings settings, CancellationToken token)
    {
        _console.CommandHeader().Render("Export snapshots");
        var path = Path.GetFullPath(settings.Output!);

        return GetFormat(settings.Format, path)
            .Bind(format => EnsureWritable(path, settings.Force).Map(_ => format))
            .Bind(format => SnapshotScope.Resolve(_console, settings.All, settings.CollectionId)
                .Bind(scope => scope.GetPackages(_dbContext, tracking: false))
                .Bind(packages => Export(packages, settings, format, path)))
            .Render(_console, s => $"Exported {s.Rows} rows for {s.Packages} packages to '{s.Path}'.");
    }

    private static Result<ExportFormat> GetFormat(ExportFormat? format, string path) =>
        format ?? Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".csv" => ExportFormat.Csv,
            ".json" => ExportFormat.Json,
            _ => Result<ExportFormat>.Failure(Errors.ExportFormatUnknown(path))
        };

    private Result<string> EnsureWritable(string path, bool force) =>
        force || !_files.Exists(path) ? path : Result<string>.Failure(Errors.ExportFileExists(path));

    private Result<ExportSummary> Export(
        TrackedPackageEntity[] packages,
        Settings settings,
        ExportFormat format,
        string path)
    {
        var from = settings.From ?? DateOnly.MinValue;
        var to = settings.To ?? DateOnly.MaxValue;
        var content = settings.Versions
            ? _dbContext.GetVersionDownloadRows(packages, from, to)
                        .Map(rows => (Rows: rows.Length, Text: SnapshotExportWriter.Write(rows, format)))
            : _dbContext.GetPackageDownloadRows(packages, from, to)
                        .Map(rows => (Rows: rows.Length, Text: SnapshotExportWriter.Write(rows, format)));

        return content.Bind(c => Try.Run(() =>
        {
            _files.EnsureFolderExists(Path.GetDirectoryName(path)!);
            _files.WriteAllText(path, c.Text);
            return Result<ExportSummary>.Success(new(c.Rows, packages.Length, path));
        }));
    }
}
