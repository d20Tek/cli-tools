using System.Globalization;
using System.Text;
using System.Text.Json;

namespace D20Tek.NuGet.Portfolio.Features.Export;

internal static class SnapshotExportWriter
{
    private const string DateFormat = "yyyy-MM-dd";
    private const string LineEnd = "\r\n";

    private static readonly JsonSerializerOptions _jsonOptions =
        new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public static string Write(PackageDownloadRow[] rows, ExportFormat format) =>
        format == ExportFormat.Json
            ? JsonSerializer.Serialize(rows, _jsonOptions)
            : ToCsv(
                ["packageId", "date", "downloads"],
                rows.Select(r => new[] { r.PackageId, Date(r.Date), Number(r.Downloads) }));

    public static string Write(VersionDownloadRow[] rows, ExportFormat format) =>
        format == ExportFormat.Json
            ? JsonSerializer.Serialize(rows, _jsonOptions)
            : ToCsv(
                ["packageId", "version", "date", "downloads"],
                rows.Select(r => new[] { r.PackageId, r.Version, Date(r.Date), Number(r.Downloads) }));

    private static string ToCsv(string[] header, IEnumerable<string[]> rows)
    {
        var csv = new StringBuilder().Append(string.Join(',', header)).Append(LineEnd);
        foreach (var row in rows)
            csv.Append(string.Join(',', row.Select(Escape))).Append(LineEnd);

        return csv.ToString();
    }

    private static string Escape(string field) =>
        field.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? $"\"{field.Replace("\"", "\"\"")}\"" : field;

    private static string Date(DateOnly date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

    private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);
}
