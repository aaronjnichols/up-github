namespace UnifiedPlatform.DocumentProcessor.Service.Services;

public interface IFileSystem
{
    void CreateDirectory(string path);
    void DeleteDirectory(string path, bool recursive);
    bool DirectoryExists(string path);
    string[] GetFiles(string path, string searchPattern);
    Stream OpenRead(string path);
    void WriteAllText(string path, string contents);
    string GetCurrentDirectory();
}
