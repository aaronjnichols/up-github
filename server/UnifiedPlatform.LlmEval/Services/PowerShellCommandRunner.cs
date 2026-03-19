using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using UnifiedPlatform.LlmEval.Models;

namespace UnifiedPlatform.LlmEval.Services
{
    internal sealed class PowerShellCommandRunner
    {
        private const string ProgressPrefix = "LLMEVAL_VALIDATOR:";
        private static readonly JsonSerializerOptions ProgressJsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public ValidatorExecutionResult Run(
            string workdir,
            string command,
            int timeoutSeconds,
            string logPath,
            CancellationToken cancellationToken,
            Action<ValidatorTelemetry>? onProgress = null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);

            var startInfo = new ProcessStartInfo("powershell", $"-NoProfile -ExecutionPolicy Bypass -Command \"{command.Replace("\"", "`\"")}\"")
            {
                WorkingDirectory = workdir,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start PowerShell.");
            var startedAt = DateTimeOffset.Now;
            var outputBuilder = new StringBuilder();
            var outputLock = new object();
            var lastHeartbeatAt = startedAt;
            var telemetryState = new ValidatorTelemetryState(workdir, timeoutSeconds, command, startedAt);

            process.OutputDataReceived += (_, args) =>
            {
                if (args.Data is null)
                {
                    return;
                }

                if (TryApplyStructuredProgress(args.Data, telemetryState))
                {
                    onProgress?.Invoke(BuildRunningTelemetry(telemetryState, logPath, SnapshotOutput()));
                    return;
                }

                lock (outputLock)
                {
                    outputBuilder.AppendLine(args.Data);
                }

                telemetryState.LastOutputAt = DateTimeOffset.Now;
            };

            process.ErrorDataReceived += (_, args) =>
            {
                if (args.Data is null)
                {
                    return;
                }

                if (TryApplyStructuredProgress(args.Data, telemetryState))
                {
                    onProgress?.Invoke(BuildRunningTelemetry(telemetryState, logPath, SnapshotOutput()));
                    return;
                }

                lock (outputLock)
                {
                    outputBuilder.AppendLine(args.Data);
                }

                telemetryState.LastOutputAt = DateTimeOffset.Now;
            };

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            onProgress?.Invoke(BuildRunningTelemetry(telemetryState, logPath, "Waiting for output..."));

            while (!process.WaitForExit(250))
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    try
                    {
                        process.Kill(true);
                    }
                    catch
                    {
                    }

                    File.WriteAllText(logPath, "Command cancelled.");
                    throw new OperationCanceledException("Validator execution cancelled.", cancellationToken);
                }

                var now = DateTimeOffset.Now;
                if (now - lastHeartbeatAt >= TimeSpan.FromSeconds(1))
                {
                    lastHeartbeatAt = now;
                    onProgress?.Invoke(BuildRunningTelemetry(telemetryState, logPath, SnapshotOutput()));
                }

                if (DateTimeOffset.Now - startedAt <= TimeSpan.FromSeconds(timeoutSeconds))
                {
                    continue;
                }

                try
                {
                    process.Kill(true);
                }
                catch
                {
                }

                File.WriteAllText(logPath, "Command timed out.");
                var timedOutAt = DateTimeOffset.Now;
                return new ValidatorExecutionResult
                {
                    DisplayName = telemetryState.DisplayName,
                    Family = telemetryState.Family,
                    Command = command,
                    WorkingDirectory = workdir,
                    TimeoutSeconds = timeoutSeconds,
                    Phase = "timed_out",
                    Subcommand = telemetryState.Subcommand,
                    LastOutputAt = telemetryState.LastOutputAt,
                    SilentSeconds = Math.Max(0, Math.Round((timedOutAt - telemetryState.LastOutputAt).TotalSeconds, 2)),
                    ExpectedPhases = telemetryState.ExpectedPhases,
                    ExitCode = -1,
                    Passed = false,
                    LogPath = logPath,
                    StartedAt = startedAt,
                    FinishedAt = timedOutAt,
                    DurationSeconds = Math.Round((timedOutAt - startedAt).TotalSeconds, 2),
                    OutputPreview = "Command timed out."
                };
            }

            process.WaitForExit();
            string combinedOutput;
            lock (outputLock)
            {
                combinedOutput = outputBuilder.ToString().TrimEnd();
            }

            if (string.IsNullOrWhiteSpace(combinedOutput))
            {
                combinedOutput = Environment.NewLine;
            }

            File.WriteAllText(logPath, combinedOutput);
            var finishedAt = DateTimeOffset.Now;

            return new ValidatorExecutionResult
            {
                DisplayName = telemetryState.DisplayName,
                Family = telemetryState.Family,
                Command = command,
                WorkingDirectory = workdir,
                TimeoutSeconds = timeoutSeconds,
                Phase = string.IsNullOrWhiteSpace(telemetryState.Phase) ? (process.ExitCode == 0 ? "completed" : "failed") : telemetryState.Phase,
                Subcommand = telemetryState.Subcommand,
                LastOutputAt = telemetryState.LastOutputAt,
                SilentSeconds = Math.Max(0, Math.Round((finishedAt - telemetryState.LastOutputAt).TotalSeconds, 2)),
                ExpectedPhases = telemetryState.ExpectedPhases,
                ExitCode = process.ExitCode,
                Passed = process.ExitCode == 0,
                LogPath = logPath,
                StartedAt = startedAt,
                FinishedAt = finishedAt,
                DurationSeconds = Math.Round((finishedAt - startedAt).TotalSeconds, 2),
                OutputPreview = CreatePreview(combinedOutput)
            };

            string SnapshotOutput()
            {
                lock (outputLock)
                {
                    return CreatePreview(outputBuilder.ToString());
                }
            }
        }

        private static string CreatePreview(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "No output.";
            }

            var normalized = value.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
            const int maxLines = 18;
            const int maxLength = 1600;
            var lines = normalized.Split('\n');
            var tail = lines.Length <= maxLines ? lines : lines[^maxLines..];
            var preview = string.Join(Environment.NewLine, tail);
            return preview.Length <= maxLength ? preview : preview[^maxLength..];
        }

        private static ValidatorTelemetry BuildRunningTelemetry(ValidatorTelemetryState state, string logPath, string outputPreview)
            => new()
            {
                DisplayName = state.DisplayName,
                Family = state.Family,
                Command = state.Command,
                WorkingDirectory = state.WorkingDirectory,
                TimeoutSeconds = state.TimeoutSeconds,
                Phase = state.Phase,
                Subcommand = state.Subcommand,
                LastOutputAt = state.LastOutputAt,
                SilentSeconds = Math.Max(0, Math.Round((DateTimeOffset.Now - state.LastOutputAt).TotalSeconds, 2)),
                ExpectedPhases = state.ExpectedPhases,
                IsRunning = true,
                Passed = false,
                ExitCode = 0,
                LogPath = logPath,
                StartedAt = state.StartedAt,
                DurationSeconds = Math.Round((DateTimeOffset.Now - state.StartedAt).TotalSeconds, 2),
                ProgressDetail = BuildProgressDetail(state),
                OutputPreview = string.IsNullOrWhiteSpace(outputPreview) ? "Waiting for output..." : outputPreview
            };

        private static string BuildProgressDetail(ValidatorTelemetryState state)
        {
            var phase = string.IsNullOrWhiteSpace(state.Phase) ? "run" : state.Phase;
            var detail = string.IsNullOrWhiteSpace(state.Detail) ? $"running {phase}" : state.Detail;
            var silentSeconds = Math.Max(0, (DateTimeOffset.Now - state.LastOutputAt).TotalSeconds);
            return silentSeconds >= 2
                ? $"{detail} • silent for {silentSeconds:F0}s"
                : detail;
        }

        private static bool TryApplyStructuredProgress(string line, ValidatorTelemetryState state)
        {
            if (!line.StartsWith(ProgressPrefix, StringComparison.Ordinal))
            {
                return false;
            }

            var payload = line[ProgressPrefix.Length..];
            ValidatorProgressMessage? progress;
            try
            {
                progress = JsonSerializer.Deserialize<ValidatorProgressMessage>(payload, ProgressJsonOptions);
            }
            catch (JsonException)
            {
                return false;
            }

            if (progress is null)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(progress.DisplayName))
            {
                state.DisplayName = progress.DisplayName;
            }

            if (!string.IsNullOrWhiteSpace(progress.Family))
            {
                state.Family = progress.Family;
            }

            if (!string.IsNullOrWhiteSpace(progress.Command))
            {
                state.Command = progress.Command;
            }

            if (!string.IsNullOrWhiteSpace(progress.Phase))
            {
                state.Phase = progress.Phase;
            }

            if (!string.IsNullOrWhiteSpace(progress.Detail))
            {
                state.Detail = progress.Detail;
            }

            if (!string.IsNullOrWhiteSpace(progress.Subcommand))
            {
                state.Subcommand = progress.Subcommand;
            }

            if (!string.IsNullOrWhiteSpace(progress.ExpectedPhases))
            {
                state.ExpectedPhases = progress.ExpectedPhases.Replace(",", " -> ", StringComparison.Ordinal);
            }

            return true;
        }

        private sealed class ValidatorTelemetryState
        {
            public ValidatorTelemetryState(string workingDirectory, int timeoutSeconds, string command, DateTimeOffset startedAt)
            {
                WorkingDirectory = workingDirectory;
                TimeoutSeconds = timeoutSeconds;
                Command = command;
                StartedAt = startedAt;
                LastOutputAt = startedAt;
                Detail = "starting validator";
                Phase = "starting";
                DisplayName = "Validator";
                Family = "generic";
            }

            public string DisplayName { get; set; }
            public string Family { get; set; }
            public string Command { get; set; }
            public string WorkingDirectory { get; }
            public int TimeoutSeconds { get; }
            public string Phase { get; set; }
            public string Subcommand { get; set; } = string.Empty;
            public string Detail { get; set; }
            public string ExpectedPhases { get; set; } = string.Empty;
            public DateTimeOffset StartedAt { get; }
            public DateTimeOffset LastOutputAt { get; set; }
        }

        private sealed class ValidatorProgressMessage
        {
            public string DisplayName { get; set; } = string.Empty;
            public string Family { get; set; } = string.Empty;
            public string Command { get; set; } = string.Empty;
            public string Phase { get; set; } = string.Empty;
            public string Detail { get; set; } = string.Empty;
            public string Subcommand { get; set; } = string.Empty;
            public string ExpectedPhases { get; set; } = string.Empty;
        }
    }
}
