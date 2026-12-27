using D20Tek.NuGet.Portfolio.Domain.Trends;

namespace D20Tek.NuGet.Portfolio.Features.Helpers;

internal static class TrendFormatter
{
    public const string Missing = "-";

    public static string FormatTotal(DownloadPoint? latest) => latest?.Downloads.ToString("N0") ?? Missing;

    public static string FormatGain(Gain? gain) =>
        gain is null ? Missing : $"{(gain.IsExact ? "" : "~")}{FormatSigned(gain.Value)}";

    public static string FormatSigned(long value) => value > 0 ? $"+{value:N0}" : value.ToString("N0");

    public static string FormatPortfolioGain(PortfolioTrend portfolio, bool inexact = false) =>
        portfolio.PackagesLeftOut == portfolio.PackageCount
            ? Missing
            : $"{(inexact ? "~" : "")}{FormatSigned(portfolio.Gain)}";

    public static string FormatChange(double? change, bool unicode) =>
        change switch
        {
            null => Missing,
            > 0 => $"[green]{(unicode ? "▲" : "^")} {FormatPercent(change.Value)}[/]",
            < 0 => $"[red]{(unicode ? "▼" : "v")} {FormatPercent(change.Value)}[/]",
            _ => $"= {FormatPercent(0)}"
        };

    private static string FormatPercent(double change) => $"{Math.Abs(change) * 100:N0}%";
}
