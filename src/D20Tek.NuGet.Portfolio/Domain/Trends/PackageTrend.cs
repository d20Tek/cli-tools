namespace D20Tek.NuGet.Portfolio.Domain.Trends;

public sealed record PackageTrend(DownloadPoint? Latest, Gain? Gain, Gain? PreviousGain, double? Change);
