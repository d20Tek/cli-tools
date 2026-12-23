namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

internal sealed class TempDatabaseFile : IDisposable
{
    public string FilePath { get; } = Path.Combine(Path.GetTempPath(), $"nu-port-test-{Guid.NewGuid()}.db");

    public string ConnectionString => $"Data Source={FilePath}";

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(FilePath);
    }
}
