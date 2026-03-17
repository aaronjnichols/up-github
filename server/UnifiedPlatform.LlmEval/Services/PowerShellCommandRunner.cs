using System;
using System.Diagnostics;
using System.IO;
using UnifiedPlatform.LlmEval.Models;

namespace UnifiedPlatform.LlmEval.Services
{
    internal sealed class PowerShellCommandRunner
    {
        public ValidatorExecutionResult Run(string workdir, string command, int timeoutSeconds, string logPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);

            var startInfo = new ProcessStartInfo("powershell", $"-NoProfile -Command \"{command.Replace("\"", "`\"")}\"")
            {
                WorkingDirectory = workdir,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start PowerShell.");
            if (!process.WaitForExit(timeoutSeconds * 1000))
            {
                try
                {
                    process.Kill(true);
                }
                catch
                {
                }

                File.WriteAllText(logPath, "Command timed out.");
                return new ValidatorExecutionResult
                {
                    Command = command,
                    ExitCode = -1,
                    Passed = false,
                    LogPath = logPath
                };
            }

            var output = process.StandardOutput.ReadToEnd();
            var error = process.StandardError.ReadToEnd();
            File.WriteAllText(logPath, output + Environment.NewLine + error);

            return new ValidatorExecutionResult
            {
                Command = command,
                ExitCode = process.ExitCode,
                Passed = process.ExitCode == 0,
                LogPath = logPath
            };
        }
    }
}
