using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using UnifiedPlatform.LlmEval.Models;

namespace UnifiedPlatform.LlmEval.Services
{
    internal static class PatchTaskSupport
    {
        public static void PrepareWorkspace(TaskDefinition task, string projectRoot, string worktreeRoot)
        {
            if (string.IsNullOrWhiteSpace(task.SeedDirectory) || string.IsNullOrWhiteSpace(task.WorkspaceDirectory))
            {
                throw new InvalidOperationException($"Patch task {task.Id} is missing SeedDirectory or WorkspaceDirectory.");
            }

            var source = Path.Combine(projectRoot, task.SeedDirectory);
            var destination = Path.Combine(worktreeRoot, task.WorkspaceDirectory);

            if (Directory.Exists(destination))
            {
                Directory.Delete(destination, true);
            }

            CopyDirectory(source, destination);
        }

        public static void ApplyCanonicalFiles(TaskDefinition task, string projectRoot, string worktreeRoot)
        {
            if (string.IsNullOrWhiteSpace(task.CanonicalDirectory))
            {
                throw new InvalidOperationException($"Patch task {task.Id} is missing CanonicalDirectory.");
            }

            var sourceRoot = Path.Combine(projectRoot, task.CanonicalDirectory);
            if (!Directory.Exists(sourceRoot))
            {
                throw new DirectoryNotFoundException($"Could not find canonical directory: {sourceRoot}");
            }

            foreach (var editableFile in task.EditableFiles)
            {
                var relativePath = Path.GetRelativePath(task.WorkspaceDirectory!, editableFile);
                var canonicalFile = Path.Combine(sourceRoot, relativePath);
                if (!File.Exists(canonicalFile))
                {
                    throw new FileNotFoundException($"Could not find canonical file '{relativePath}' for task {task.Id}.", canonicalFile);
                }

                var targetFile = Path.Combine(worktreeRoot, editableFile);
                Directory.CreateDirectory(Path.GetDirectoryName(targetFile)!);
                File.Copy(canonicalFile, targetFile, true);
                File.SetLastWriteTimeUtc(targetFile, DateTime.UtcNow);
            }
        }

        public static void EnsureClientNodeModules(string repoRoot, string worktreeRoot)
        {
            var sourceNodeModules = Path.Combine(repoRoot, "client", "node_modules");
            if (!Directory.Exists(sourceNodeModules))
            {
                return;
            }

            var worktreeClient = Path.Combine(worktreeRoot, "client");
            if (!Directory.Exists(worktreeClient))
            {
                return;
            }

            var targetNodeModules = Path.Combine(worktreeClient, "node_modules");
            if (Directory.Exists(targetNodeModules))
            {
                return;
            }

            var startInfo = new System.Diagnostics.ProcessStartInfo(
                "cmd",
                $"/c mklink /J \"{targetNodeModules}\" \"{sourceNodeModules}\"")
            {
                WorkingDirectory = worktreeClient,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = System.Diagnostics.Process.Start(startInfo)
                ?? throw new InvalidOperationException("Failed to create node_modules junction.");
            process.WaitForExit();

            if (process.ExitCode != 0 && !Directory.Exists(targetNodeModules))
            {
                var error = process.StandardError.ReadToEnd();
                throw new InvalidOperationException($"Failed to create client node_modules junction: {error}");
            }
        }

        public static List<ValidatorExecutionResult> RunFileAssertions(
            TaskDefinition task,
            string worktreeRoot,
            string validatorRoot,
            int repairRound)
        {
            Directory.CreateDirectory(validatorRoot);
            var results = new List<ValidatorExecutionResult>();
            if (task.FileAssertions.Count == 0)
            {
                return results;
            }

            for (var index = 0; index < task.FileAssertions.Count; index++)
            {
                var assertion = task.FileAssertions[index];
                var startedAt = DateTimeOffset.Now;
                var logPath = Path.Combine(validatorRoot, $"repair-{repairRound}-assertion-{index + 1}.log");
                var path = Path.Combine(worktreeRoot, assertion.Path);
                if (!File.Exists(path))
                {
                    var message = $"File assertion target not found: {assertion.Path}";
                    File.WriteAllText(logPath, message);
                    var finishedAt = DateTimeOffset.Now;
                    results.Add(new ValidatorExecutionResult
                    {
                        Command = $"file-assertion:{assertion.Description}",
                        ExitCode = -1,
                        Passed = false,
                        LogPath = logPath,
                        StartedAt = startedAt,
                        FinishedAt = finishedAt,
                        DurationSeconds = Math.Round((finishedAt - startedAt).TotalSeconds, 2),
                        OutputPreview = message
                    });
                    continue;
                }

                var content = File.ReadAllText(path);
                var failures = new List<string>();

                foreach (var required in assertion.MustContain)
                {
                    if (!content.Contains(required, StringComparison.Ordinal))
                    {
                        failures.Add($"Missing required text: {required}");
                    }
                }

                foreach (var forbidden in assertion.MustNotContain)
                {
                    if (content.Contains(forbidden, StringComparison.Ordinal))
                    {
                        failures.Add($"Found forbidden text: {forbidden}");
                    }
                }

                string output;
                if (failures.Count == 0)
                {
                    output = $"Assertion passed for {assertion.Path}";
                    File.WriteAllText(logPath, output);
                }
                else
                {
                    output = string.Join(Environment.NewLine, failures.Prepend($"Assertion failed for {assertion.Path}"));
                    File.WriteAllText(logPath, output);
                }

                var completedAt = DateTimeOffset.Now;

                results.Add(new ValidatorExecutionResult
                {
                    Command = $"file-assertion:{assertion.Description}",
                    ExitCode = failures.Count == 0 ? 0 : -1,
                    Passed = failures.Count == 0,
                    LogPath = logPath,
                    StartedAt = startedAt,
                    FinishedAt = completedAt,
                    DurationSeconds = Math.Round((completedAt - startedAt).TotalSeconds, 2),
                    OutputPreview = output.Length <= 240 ? output : output[..240] + " ..."
                });
            }

            return results;
        }

        public static List<ValidatorExecutionResult> RunValidators(
            TaskDefinition task,
            string worktreeRoot,
            string validatorRoot,
            int repairRound,
            string validatorWrapperPath,
            PowerShellCommandRunner commandRunner,
            CancellationToken cancellationToken,
            Action<int, ValidatorCommandDefinition, ValidatorTelemetry>? onValidatorStarted = null,
            Action<int, ValidatorCommandDefinition, ValidatorTelemetry>? onValidatorProgress = null)
        {
            Directory.CreateDirectory(validatorRoot);
            var results = RunFileAssertions(task, worktreeRoot, validatorRoot, repairRound);

            for (var index = 0; index < task.ValidatorCommands.Count; index++)
            {
                var validator = task.ValidatorCommands[index];
                var workingDirectory = Path.Combine(worktreeRoot, validator.WorkingDirectory);
                var logPath = Path.Combine(validatorRoot, $"repair-{repairRound}-validator-{index + 1}.log");
                var family = ResolveValidatorFamily(validator);
                var displayName = ResolveDisplayName(validator);
                var expectedPhases = ResolveExpectedPhases(validator, family);
                var wrappedCommand = BuildWrappedCommand(validatorWrapperPath, displayName, family, validator.Command, expectedPhases);
                var initialTelemetry = new ValidatorTelemetry
                {
                    DisplayName = displayName,
                    Family = family,
                    Command = validator.Command,
                    WorkingDirectory = workingDirectory,
                    TimeoutSeconds = validator.TimeoutSeconds,
                    Phase = "queued",
                    ExpectedPhases = string.Join(" -> ", expectedPhases),
                    IsRunning = true,
                    ExitCode = 0,
                    StartedAt = DateTimeOffset.Now,
                    LogPath = logPath,
                    ProgressDetail = $"queued ({index + 1}/{task.ValidatorCommands.Count})",
                    OutputPreview = "Waiting for output..."
                };
                onValidatorStarted?.Invoke(index, validator, initialTelemetry);

                results.Add(commandRunner.Run(
                    workingDirectory,
                    wrappedCommand,
                    validator.TimeoutSeconds,
                    logPath,
                    cancellationToken,
                    telemetry => onValidatorProgress?.Invoke(index, validator, telemetry)));
            }

            return results;
        }

        private static string BuildWrappedCommand(string validatorWrapperPath, string displayName, string family, string command, IReadOnlyList<string> expectedPhases)
            => string.Join(
                " ",
                "&",
                QuotePowerShell(validatorWrapperPath),
                "-DisplayName",
                QuotePowerShell(displayName),
                "-Family",
                QuotePowerShell(family),
                "-Command",
                QuotePowerShell(command),
                "-ExpectedPhases",
                QuotePowerShell(string.Join(",", expectedPhases)));

        private static string ResolveDisplayName(ValidatorCommandDefinition validator)
            => !string.IsNullOrWhiteSpace(validator.DisplayName)
                ? validator.DisplayName
                : validator.Command.StartsWith("dotnet test", StringComparison.OrdinalIgnoreCase)
                    ? ".NET tests"
                    : validator.Command.StartsWith("dotnet run", StringComparison.OrdinalIgnoreCase)
                        ? ".NET run"
                        : validator.Command.StartsWith("node ", StringComparison.OrdinalIgnoreCase)
                            ? "Node validator"
                            : "Validator command";

        private static string ResolveValidatorFamily(ValidatorCommandDefinition validator)
            => !string.IsNullOrWhiteSpace(validator.Family)
                ? validator.Family
                : validator.Command.StartsWith("dotnet test", StringComparison.OrdinalIgnoreCase)
                    ? "dotnet-test"
                    : validator.Command.StartsWith("dotnet run", StringComparison.OrdinalIgnoreCase)
                        ? "dotnet-run"
                        : validator.Command.StartsWith("node ", StringComparison.OrdinalIgnoreCase)
                            ? "node-script"
                            : "generic";

        private static IReadOnlyList<string> ResolveExpectedPhases(ValidatorCommandDefinition validator, string family)
            => validator.ExpectedPhases.Count > 0
                ? validator.ExpectedPhases
                : family switch
                {
                    "dotnet-test" => new[] { "starting", "restore", "build", "test", "completed" },
                    "dotnet-run" => new[] { "starting", "restore", "build", "run", "completed" },
                    "node-script" => new[] { "starting", "run", "completed" },
                    _ => new[] { "starting", "run", "completed" }
                };

        private static string QuotePowerShell(string value)
            => $"'{value.Replace("'", "''", StringComparison.Ordinal)}'";

        private static void CopyDirectory(string source, string destination)
        {
            Directory.CreateDirectory(destination);

            foreach (var directory in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
            {
                Directory.CreateDirectory(directory.Replace(source, destination, StringComparison.OrdinalIgnoreCase));
            }

            foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                var target = file.Replace(source, destination, StringComparison.OrdinalIgnoreCase);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target, true);
            }
        }
    }
}
