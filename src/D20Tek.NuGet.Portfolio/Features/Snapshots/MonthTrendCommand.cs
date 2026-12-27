using D20Tek.NuGet.Portfolio.Persistence;

namespace D20Tek.NuGet.Portfolio.Features.Snapshots;

internal sealed class MonthTrendCommand(IAnsiConsole console, AppDbContext dbContext) :
    TrendViewCommand(console, dbContext, TrendView.Month);
