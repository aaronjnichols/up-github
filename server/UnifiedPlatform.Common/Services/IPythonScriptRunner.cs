
namespace UnifiedPlatform.Common.Services
{
    public interface IPythonScriptRunner
    {
        string GetPythonPath();

        string GetScriptPath(string scriptName);

        /// <summary>
        /// Gets the fully qualified name of a Python module within a specified package.
        /// </summary>
        /// <param name="packageName">The name of the Python package containing the module. Must correspond to a directory under the 'scripts'
        /// folder in the application's content root.</param>
        /// <param name="moduleName">The name of the Python module (without the '.py' extension) whose fully qualified name is to be retrieved.</param>
        /// <returns>A string representing the fully qualified name of the specified Python module within the given package.</returns>
        /// <exception cref="FileNotFoundException">Thrown if the specified package directory or module file does not exist.</exception>
        string GetModuleName(string packageName, string moduleName);

        Task<int> RunModuleAsync(PythonModuleOptions options);

        Task<int> RunAsync(string pythonPath, string scriptPath, string arguments, Action<string> onOutput, Action<string> onError, CancellationToken stoppingToken);
        string GetWorkingDirectory();
    }
}
