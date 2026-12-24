global using D20Tek.Functional;
global using D20Tek.Functional.Async;
global using D20Tek.Spectre.Console.Extensions;
global using Spectre.Console;
global using Spectre.Console.Cli;
global using System.ComponentModel;
global using D20Tek.Tools.Common;
global using D20Tek.Tools.Common.Controls;
global using System.Reflection;

namespace D20Tek.NuGet.Portfolio;

internal static class Globals
{
    public const int S_OK = 0;

    public const int S_PARTIAL = 1;

    public const int S_EXIT = unchecked((int)0x80000001);

    public const int E_FAIL = -1;

    public const string AppTitle = "NuGet Portfolio";

    public static string AppVersion => GetVersion(typeof(Globals).Assembly);

    public const string AppInitializeSuccessMsg = "How are your NuGet packages performing today?";

    public const string AppGetStartedMsg = "[green]Running interactive mode.[/] Type 'exit' to quit or '--help' to see available commands.";

    public const string AppPrompt = "nu-port>";

    public const string AppExitMessage = "Bye!";

    internal static string GetVersion(Assembly assembly) =>
        (assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0")
            .Split('+')[0];
}
