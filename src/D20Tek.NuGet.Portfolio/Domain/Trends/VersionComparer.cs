namespace D20Tek.NuGet.Portfolio.Domain.Trends;

// orders NuGet versions like SemVer: numeric parts by value, a release after its prereleases, and
// prerelease labels part by part with numbers before text. Build metadata after '+' is ignored.
public sealed class VersionComparer : IComparer<string>
{
    public static readonly VersionComparer Instance = new();

    public int Compare(string? x, string? y)
    {
        var (xCore, xLabel) = Split(x ?? "");
        var (yCore, yLabel) = Split(y ?? "");

        var core = CompareParts(xCore.Split('.'), yCore.Split('.'), missingAsZero: true);
        if (core != 0) return core;

        return (xLabel, yLabel) switch
        {
            (null, null) => 0,
            (null, _) => 1,
            (_, null) => -1,
            _ => CompareParts(xLabel.Split('.'), yLabel.Split('.'), missingAsZero: false)
        };
    }

    private static (string Core, string? Label) Split(string version)
    {
        var plus = version.IndexOf('+');
        var trimmed = plus >= 0 ? version[..plus] : version;
        var dash = trimmed.IndexOf('-');
        return dash >= 0 ? (trimmed[..dash], trimmed[(dash + 1)..]) : (trimmed, null);
    }

    private static int CompareParts(string[] x, string[] y, bool missingAsZero)
    {
        for (var i = 0; i < Math.Max(x.Length, y.Length); i++)
        {
            if (!missingAsZero && (i >= x.Length || i >= y.Length)) return x.Length.CompareTo(y.Length);

            var result = ComparePart(i < x.Length ? x[i] : "0", i < y.Length ? y[i] : "0");
            if (result != 0) return result;
        }

        return 0;
    }

    private static int ComparePart(string x, string y) =>
        (long.TryParse(x, out var xNumber), long.TryParse(y, out var yNumber)) switch
        {
            (true, true) => xNumber.CompareTo(yNumber),
            (true, false) => -1,
            (false, true) => 1,
            _ => StringComparer.OrdinalIgnoreCase.Compare(x, y)
        };
}
