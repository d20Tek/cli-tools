using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Features.Schedule;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.NuGet.Portfolio.Services;
using D20Tek.Tools.Common.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace D20Tek.NuGet.Portfolio;

internal static class AppServiceCollection
{
    public static IServiceCollection Initialize(string connectionString) =>
        CreateAppServiceCollection(connectionString).ApplyMigrations();

    private static IServiceCollection CreateAppServiceCollection(string connectionString) =>
        new ServiceCollection().AddDatabase(connectionString)
                               .AddLogging(config =>
                               {
                                   config.AddConsole();
                                   config.SetMinimumLevel(LogLevel.Warning);
                               }).AddServiceClients();

    private static IServiceCollection ApplyMigrations(this IServiceCollection services)
    {
        var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<AppDbContext>()
                             .ApplyMigrations();

        return services;
    }

    private static IServiceCollection AddServiceClients(this IServiceCollection services) =>
        services.ToIdentity()
                .Iter(s => s.AddHttpClient<INuGetSearchClient, NuGetSearchClient>(client =>
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("NuGet.Portfolio/1.0")))
                .Iter(s => s.AddSingleton<IFileSystemAdapter, FileSystemAdapter>())
                .Iter(s => s.AddSingleton<IProcessRunner, ProcessRunner>())
                .Iter(s => s.AddSingleton(ScheduleHost.Current()))
                .Iter(s => s.AddSingleton(p => SnapshotScheduler.Create(
                    SnapshotScheduler.CurrentPlatform,
                    p.GetRequiredService<IProcessRunner>(),
                    p.GetRequiredService<IFileSystemAdapter>(),
                    p.GetRequiredService<ScheduleHost>())))
                .Get();
}
