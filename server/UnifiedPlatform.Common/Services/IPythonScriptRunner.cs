
namespace UnifiedPlatform.Common.Services
{
    public interface IPythonScriptRunner
    {
        string GetPythonPath();

        string GetScriptPath(string scriptName);

        Task<int> RunModuleAsync(PythonModuleOptions options);

        Task<int> RunAsync(string pythonPath, string scriptPath, string arguments, Action<string> onOutput, Action<string> onError, CancellationToken stoppingToken);
        string GetWorkingDirectory();
    }
}
