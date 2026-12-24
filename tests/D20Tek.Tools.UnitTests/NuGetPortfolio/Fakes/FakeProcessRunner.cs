using D20Tek.NuGet.Portfolio.Abstractions;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

[ExcludeFromCodeCoverage]
internal sealed class FakeProcessRunner : IProcessRunner
{
    private readonly Dictionary<string, ProcessResult> _results = [];
    private readonly HashSet<string> _throws = [];

    public List<string> Calls { get; } = [];

    public FakeProcessRunner Returns(string commandStart, int exitCode, string output = "", string error = "")
    {
        _results[commandStart] = new ProcessResult(exitCode, output, error);
        return this;
    }

    public FakeProcessRunner Throws(string commandStart)
    {
        _throws.Add(commandStart);
        return this;
    }

    public ProcessResult Run(string fileName, IReadOnlyList<string> arguments)
    {
        var command = $"{fileName} {string.Join(' ', arguments)}";
        Calls.Add(command);

        if (_throws.Any(command.StartsWith)) throw new InvalidOperationException($"Can't start {fileName}.");
        return _results.Where(r => command.StartsWith(r.Key, StringComparison.Ordinal))
                       .OrderByDescending(r => r.Key.Length)
                       .Select(r => r.Value)
                       .FirstOrDefault() ?? new ProcessResult(0, string.Empty, string.Empty);
    }
}
