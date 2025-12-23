using System.Diagnostics;
using Microsoft.Extensions.Hosting;

namespace UnifiedPlatform.DocumentProcessor.Service.Services
{
    public interface IPythonScriptRunner
    {
        string GetPythonPath();
        string GetScriptPath(string scriptName);
        Task<int> RunAsync(string pythonPath, string scriptPath, string arguments, Action<string> onOutput, Action<string> onError, CancellationToken stoppingToken);
    }

    public class PythonScriptRunner : IPythonScriptRunner
    {
        private readonly IHostEnvironment _env;

        public PythonScriptRunner(IHostEnvironment env)
        {
            _env = env;
        }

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
