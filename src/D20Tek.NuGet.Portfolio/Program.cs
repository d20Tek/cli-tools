using D20Tek.NuGet.Portfolio.Configuration;
using D20Tek.NuGet.Portfolio.Features;
using D20Tek.NuGet.Portfolio.Persistence;

namespace D20Tek.NuGet.Portfolio;

public sealed class Program
{
    public static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        var services = AppServiceCollection.Initialize(DatabaseLocation.GetConnectionString());
        return await new CommandAppBuilder().WithDIContainer(services)
                                            .WithStartup<Startup>()
                                            .WithDefaultCommand<InteractiveCommand>()
                                            .Build()
                                            .RunAsync(args);
    }
}
