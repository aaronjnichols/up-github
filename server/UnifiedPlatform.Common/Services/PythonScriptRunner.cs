using System.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace UnifiedPlatform.Common.Services
{
    public class PythonScriptRunner : IPythonScriptRunner
    {
        private readonly IHostEnvironment _env;
        private readonly ILogger<PythonScriptRunner> _logger;

        public PythonScriptRunner(
            IHostEnvironment env,
            ILogger<PythonScriptRunner> logger
        )
        {
            _env = env;
            _logger = logger;
        }

        public string GetWorkingDirectory() => Path.Combine(_env.ContentRootPath, "scripts");

        public string GetPythonPath()
        {
            var repoRoot = _env.ContentRootPath;

            // Walk up to find the .venv folder (up to 5 levels)
            for (int i = 0; i < 5; i++)
            {
                if (Directory.Exists(Path.Combine(repoRoot, ".venv")))
                {
                    break;
                }
                var parent = Directory.GetParent(repoRoot);
                if (parent == null) break;
                repoRoot = parent.FullName;
            }

            var pythonPath = Path.Combine(repoRoot, ".venv", "Scripts", "python.exe");

            if (!File.Exists(pythonPath))
            {
                throw new FileNotFoundException("Python executable not found. Check the README.md file for install instructions", pythonPath);
            }

            return pythonPath;
        }

        public string GetScriptPath(string scriptName)
        {
            var scriptPath = Path.Combine(_env.ContentRootPath, "scripts", scriptName);

            if (!File.Exists(scriptPath))
            {
                throw new FileNotFoundException($"Python script not found: {scriptName}", scriptPath);
            }

            return scriptPath;
        }

        /// <inheritdoc />
        public string GetModuleName(string packageName, string moduleName)
        {
            var packagePath = Path.Combine(_env.ContentRootPath, "scripts", packageName);

            if (!Directory.Exists(packagePath))
                throw new FileNotFoundException($"Python package not found: {packageName}", packagePath);

            var moduleFileName = $"{moduleName}.py";
            var moduleFilePath = Path.Combine(packagePath, moduleFileName);

            if (!File.Exists(moduleFilePath))
                throw new FileNotFoundException($"Python module not found: {moduleFileName}", moduleFilePath);

            return $"{packageName}.{moduleName}";
        }

        public async Task<int> RunModuleAsync(PythonModuleOptions options)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = options.PythonPath,
                Arguments = $"-m {options.ModuleName} {options.Arguments}",
                WorkingDirectory = options.WorkingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = startInfo };

            process.OutputDataReceived += (sender, e) =>
            {
                if (e.Data != null) options.OnOutput(e.Data);
            };

            process.ErrorDataReceived += (sender, e) =>
            {
                if (e.Data != null) options.OnError(e.Data);
            };

            _logger.LogInformation("Running process: {FileName} {Arguments}", startInfo.FileName, startInfo.Arguments);

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync(options.StoppingToken ?? default);

            return process.ExitCode;
        }

        public async Task<int> RunAsync(string pythonPath, string scriptPath, string arguments, Action<string> onOutput, Action<string> onError, CancellationToken stoppingToken)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = pythonPath,
                Arguments = $"\"{scriptPath}\" {arguments}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = startInfo };

            process.OutputDataReceived += (sender, e) =>
            {
                if (e.Data != null) onOutput(e.Data);
            };

            process.ErrorDataReceived += (sender, e) =>
            {
                if (e.Data != null) onError(e.Data);
            };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync(stoppingToken);

            return process.ExitCode;
        }
    }
}
