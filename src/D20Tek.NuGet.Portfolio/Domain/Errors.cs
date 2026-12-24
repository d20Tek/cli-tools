namespace D20Tek.NuGet.Portfolio.Domain;

internal static class Errors
{
    public static Error EntityNotFound(string entityType, int id) =>
        Error.NotFound($"{entityType}.NotFound", $"The {entityType} with id={id} was not found.");

    public static readonly Error CollectionNameRequired =
        Error.Validation("Collection.Name.Required", "The collection name is required.");

    public static readonly Error CollectionNameMaxLength =
        Error.Validation("Collection.Name.MaxLength", "The collection name must be 64 characters or less.");

    public static readonly Error PackageIdRequired =
        Error.Validation("TrackedPackage.PackageId.Required", "The tracked package id is required.");

    public static readonly Error PackageIdMaxLength =
        Error.Validation("TrackedPackage.PackageId.MaxLength", "The tracked package id must be 256 characters or less.");

    public static readonly Error OwnerMaxLength =
        Error.Validation("TrackedPackage.Owner.MaxLength", "The tracked package owner must be 64 characters or less.");

    public static Error OwnerHasNoPackages(string owner) =>
        Error.NotFound("NuGet.Owner.NoPackages", $"No packages were found on nuget.org for owner '{owner}'.");

    public static readonly Error SnapshotScopeConflict =
        Error.Validation("Snapshot.Scope.Conflict", "Use either --collection-id or --all, not both.");

    public static readonly Error SnapshotScopeRequired =
        Error.Validation(
            "Snapshot.Scope.Required",
            "--quiet needs --collection-id or --all, because a quiet run never prompts for input.");

    public static Error ExportFormatUnknown(string path) =>
        Error.Validation(
            "Export.Format.Unknown",
            $"Can't tell the export format from '{path}'. Use a .csv or .json file, or pass --format.");

    public static Error ExportFileExists(string path) =>
        Error.Conflict("Export.File.Exists", $"The file '{path}' already exists. Use --force to overwrite it.");

    public static Error SchedulerCommandFailed(string command, int exitCode, string message) =>
        Error.Unexpected(
            "Schedule.Command.Failed",
            $"'{command}' failed with exit code {exitCode}: {message.Trim()}");

    public static readonly Error ScheduleProgramUnknown =
        Error.Unexpected("Schedule.Program.Unknown", "Can't tell where nu-port is running from.");

    public static readonly Error ScheduleNeedsAppHost =
        Error.Validation(
            "Schedule.Program.DotNetHost",
            "nu-port is running through 'dotnet', which can't be scheduled. Run the installed nu-port tool instead.");

    public static readonly Error ScheduleDefinitionUnreadable =
        Error.Unexpected("Schedule.Definition.Unreadable", "The installed schedule can't be read.");

    public static Error PackageAlreadyTracked(string packageId) =>
        Error.Conflict("TrackedPackage.AlreadyTracked", $"The package '{packageId}' is already tracked.");

    public static Error PackageNotTracked(string packageId) =>
        Error.NotFound("TrackedPackage.NotTracked", $"The package '{packageId}' is not tracked.");

    public static Error PackageAlreadyInCollection(string packageId, int collectionId) =>
        Error.Conflict(
            "TrackedPackage.AlreadyInCollection",
            $"The package '{packageId}' is already in the collection with id={collectionId}.");

    public static Error PackageNotInCollection(string packageId, int collectionId) =>
        Error.NotFound(
            "TrackedPackage.NotInCollection",
            $"The package '{packageId}' is not in the collection with id={collectionId}.");
}
