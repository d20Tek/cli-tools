namespace D20Tek.NuGet.Portfolio.Abstractions;

internal sealed record ProcessResult(int ExitCode, string Output, string Error);

internal interface IProcessRunner
{
    ProcessResult Run(string fileName, IReadOnlyList<string> arguments);
}
