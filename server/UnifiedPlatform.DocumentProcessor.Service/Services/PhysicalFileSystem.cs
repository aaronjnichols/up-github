namespace UnifiedPlatform.DocumentProcessor.Service.Services;

public class PhysicalFileSystem : IFileSystem
{
    public void CreateDirectory(string path) => Directory.CreateDirectory(path);

    public void DeleteDirectory(string path, bool recursive) => Directory.Delete(path, recursive);

    public bool DirectoryExists(string path) => Directory.Exists(path);

    public string[] GetFiles(string path, string searchPattern) => Directory.GetFiles(path, searchPattern);

    public Stream OpenRead(string path) => File.OpenRead(path);

    public void WriteAllText(string path, string contents) => File.WriteAllText(path, contents);

    public string GetCurrentDirectory() => Directory.GetCurrentDirectory();
}
