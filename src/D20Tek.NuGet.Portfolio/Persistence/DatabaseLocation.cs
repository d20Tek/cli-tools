using System.Diagnostics.CodeAnalysis;

namespace D20Tek.NuGet.Portfolio.Persistence;

internal static class DatabaseLocation
{
    public const string OverrideVariable = "NU_PORT_DB";
    private const string DatabaseFileName = "nu-port.db";

    [ExcludeFromCodeCoverage]
    public static string GetConnectionString() =>
        GetConnectionString(
            Environment.GetEnvironmentVariable,
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));

    public static string GetConnectionString(Func<string, string?> getEnvironmentVariable, string localAppData)
    {
        var path = Path.GetFullPath(ResolvePath(getEnvironmentVariable, localAppData));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return $"Data Source={path}";
    }

    private static string ResolvePath(Func<string, string?> getEnvironmentVariable, string localAppData) =>
        getEnvironmentVariable(OverrideVariable) is { } path && !string.IsNullOrWhiteSpace(path)
            ? path
            : Path.Combine(localAppData, "d20Tek", "nu-port", DatabaseFileName);
}
