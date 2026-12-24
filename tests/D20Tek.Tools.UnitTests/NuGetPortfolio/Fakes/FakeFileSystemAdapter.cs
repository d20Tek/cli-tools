using D20Tek.Tools.Common.Services;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

[ExcludeFromCodeCoverage]
internal sealed class FakeFileSystemAdapter(bool throwOnWrite = false) : IFileSystemAdapter
{
    public Dictionary<string, string> Files { get; } = new(StringComparer.OrdinalIgnoreCase);

    public List<string> Folders { get; } = [];

    public List<string> Deleted { get; } = [];

    public void DeleteFile(string path)
    {
        Deleted.Add(path);
        Files.Remove(path);
    }

    public bool EnsureFolderExists(string path)
    {
        Folders.Add(path);
        return true;
    }

    public IEnumerable<string> EnumerateFolderFiles(string path, string searchPattern) => [];

    public bool Exists(string path) => Files.ContainsKey(path);

    public bool FolderExists(string path) => Folders.Contains(path);

    public string ReadAllText(string path) => Files[path];

    public void WriteAllText(string path, string contents)
    {
        if (throwOnWrite) throw new IOException("Disk is full.");
        Files[path] = contents;
    }
}
