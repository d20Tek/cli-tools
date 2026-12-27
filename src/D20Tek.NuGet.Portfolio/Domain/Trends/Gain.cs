namespace D20Tek.NuGet.Portfolio.Domain.Trends;

public sealed record Gain(long Value, DateOnly From, DateOnly To, bool IsExact);
