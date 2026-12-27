namespace D20Tek.Tools.Common.Services;

public class FileSystemAdapter : IFileSystemAdapter
{
    public void DeleteFile(string path) => File.Delete(path);

    public bool EnsureFolderExists(string path)
    {
        if (Directory.Exists(path)) return true;

        Directory.CreateDirectory(path);
        return true;
    }

    public IEnumerable<string> EnumerateFolderFiles(string path, string searchPattern) =>
        Directory.EnumerateFiles(path, searchPattern);

    public bool Exists(string path) => File.Exists(path);

    public bool FolderExists(string path) => Directory.Exists(path);

    public string ReadAllText(string path) => File.ReadAllText(path);

    public void WriteAllText(string path, string contents) => File.WriteAllText(path, contents);
}
