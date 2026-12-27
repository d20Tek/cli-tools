namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

internal static class TestTimeZones
{
    // UTC-8 with US daylight saving rules (second Sunday in March to first Sunday in November), so tests
    // don't depend on the time zone of the machine running them.
    public static readonly TimeZoneInfo Pacific = TimeZoneInfo.CreateCustomTimeZone(
        "Test Pacific",
        TimeSpan.FromHours(-8),
        "Test Pacific",
        "Test Pacific Standard",
        "Test Pacific Daylight",
        [
            TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
                DateTime.MinValue.Date,
                DateTime.MaxValue.Date,
                TimeSpan.FromHours(1),
                TimeZoneInfo.TransitionTime.CreateFloatingDateRule(TwoAm, 3, 2, DayOfWeek.Sunday),
                TimeZoneInfo.TransitionTime.CreateFloatingDateRule(TwoAm, 11, 1, DayOfWeek.Sunday))
        ]);

    private static DateTime TwoAm => new(1, 1, 1, 2, 0, 0);
}
