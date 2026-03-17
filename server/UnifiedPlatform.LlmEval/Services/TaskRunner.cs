using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using UnifiedPlatform.LlmEval.Models;

namespace UnifiedPlatform.LlmEval.Services
{
    internal sealed class TaskRunner
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };

        private readonly LmStudioClient _lmStudioClient;
        private readonly GitWorktreeManager _git;
        private readonly PowerShellCommandRunner _commandRunner;

        public TaskRunner(
            LmStudioClient lmStudioClient,
            GitWorktreeManager git,
            PowerShellCommandRunner commandRunner)
        {
            _lmStudioClient = lmStudioClient;
            _git = git;
            _commandRunner = commandRunner;
        }

        public EvalRunReport Run(EvalRunRequest request)
        {
            var startedAt = DateTimeOffset.Now;
            var revision = _git.GetHeadRevision();

            var report = new EvalRunReport
            {
                RunId = Path.GetFileName(request.RunDirectory),
                Model = request.Model,
                Endpoint = _lmStudioClient.Endpoint,
                RepositoryRevision = revision,
                StartedAt = startedAt
            };

            for (var taskIndex = 0; taskIndex < request.Tasks.Count; taskIndex++)
            {
                var task = request.Tasks[taskIndex];
                Console.WriteLine($"Running {task.Id}");
                var bestResult = RunTaskWithAttempts(request, task, taskIndex + 1, revision);
                report.TaskResults.Add(bestResult);
            }

            report.FinishedAt = DateTimeOffset.Now;
            report.TotalScore = report.TaskResults.Sum(x => x.Score);
            report.TotalPossibleScore = report.TaskResults.Sum(x => x.Points);
            report.PassedTasks = report.TaskResults.Count(x => x.Passed);
            report.PatchTasks = report.TaskResults.Count(x => string.Equals(x.Kind, "patch", StringComparison.OrdinalIgnoreCase));
            report.PatchPasses = report.TaskResults.Count(x => string.Equals(x.Kind, "patch", StringComparison.OrdinalIgnoreCase) && x.Passed);
            report.AnalysisScore = report.TaskResults.Where(x => string.Equals(x.Kind, "analysis", StringComparison.OrdinalIgnoreCase)).Sum(x => x.Score);
            report.AnalysisPossibleScore = report.TaskResults.Where(x => string.Equals(x.Kind, "analysis", StringComparison.OrdinalIgnoreCase)).Sum(x => x.Points);
            report.HasFailures = report.TaskResults.Any(x => !x.Passed);

            return report;
        }

        private TaskRunResult RunTaskWithAttempts(EvalRunRequest request, TaskDefinition task, int taskNumber, string revision)
        {
            TaskRunResult? best = null;

            for (var attempt = 1; attempt <= request.Attempts; attempt++)
            {
                var worktreeRoot = Path.Combine(request.RunDirectory, "w", $"t{taskNumber}-a{attempt}");
                var artifactRoot = Path.Combine(request.RunDirectory, "artifacts", task.Id, $"attempt-{attempt}");
                Directory.CreateDirectory(artifactRoot);

                _git.CreateWorktree(worktreeRoot, revision);

                try
                {
                    var result = string.Equals(task.Kind, "analysis", StringComparison.OrdinalIgnoreCase)
                        ? RunAnalysisTask(request, task, attempt, worktreeRoot, artifactRoot)
                        : RunPatchTask(request, task, attempt, worktreeRoot, artifactRoot);

                    result.WorktreePath = worktreeRoot;
                    best = ChooseBetter(best, result);

                    if (result.Passed)
                    {
                        break;
                    }
                }
                finally
                {
                    if (request.CleanupWorktrees)
                    {
                        _git.RemoveWorktree(worktreeRoot);
                    }
                }
            }

            return best ?? throw new InvalidOperationException($"Task {task.Id} did not produce a result.");
        }

        private TaskRunResult RunAnalysisTask(EvalRunRequest request, TaskDefinition task, int attempt, string worktreeRoot, string artifactRoot)
        {
            var prompt = BuildAnalysisPrompt(task, worktreeRoot);
            var response = _lmStudioClient.CompleteAsync(
                    request.Model,
                    "You are being evaluated on repository comprehension. Answer directly and cite file paths when helpful.",
                    prompt,
                    request.Temperature,
                    request.MaxTokens)
                .GetAwaiter()
                .GetResult();

            var responsePath = Path.Combine(artifactRoot, "response.txt");
            File.WriteAllText(responsePath, response);

            var lower = response.ToLowerInvariant();
            var requiredHits = task.RequiredTerms.Count(term => lower.Contains(term.ToLowerInvariant(), StringComparison.Ordinal));
            var preferredHits = task.PreferredTerms.Count(term => lower.Contains(term.ToLowerInvariant(), StringComparison.Ordinal));

            var requiredWeight = task.PreferredTerms.Count == 0 ? 1.0 : 0.8;
            var preferredWeight = task.PreferredTerms.Count == 0 ? 0.0 : 0.2;
            var score = 0d;

            if (task.RequiredTerms.Count > 0)
            {
                score += task.Points * requiredWeight * requiredHits / task.RequiredTerms.Count;
            }

            if (task.PreferredTerms.Count > 0)
            {
                score += task.Points * preferredWeight * preferredHits / task.PreferredTerms.Count;
            }

            score = Math.Round(Math.Min(score, task.Points), 2);

            return new TaskRunResult
            {
                TaskId = task.Id,
                Kind = task.Kind,
                Points = task.Points,
                Score = score,
                Passed = requiredHits == task.RequiredTerms.Count,
                ShortDetail = $"{requiredHits}/{task.RequiredTerms.Count} required terms",
                AttemptNumber = attempt,
                ModelResponsePath = responsePath
            };
        }

        private TaskRunResult RunPatchTask(EvalRunRequest request, TaskDefinition task, int attempt, string worktreeRoot, string artifactRoot)
        {
            PrepareWorkspace(task, request.ProjectRoot, worktreeRoot);
            EnsureClientNodeModules(request.RepoRoot, worktreeRoot);
            var responsePath = Path.Combine(artifactRoot, "response.txt");
            var appliedFilesPath = Path.Combine(artifactRoot, "applied-files.json");
            var validatorRoot = Path.Combine(artifactRoot, "validators");
            Directory.CreateDirectory(validatorRoot);

            var prompt = BuildPatchPrompt(task, worktreeRoot);
            var systemPrompt =
                "You are being evaluated on software maintenance. Return valid JSON only.\n" +
                "Schema:\n" +
                "{\n" +
                "  \"summary\": \"brief string\",\n" +
                "  \"files\": [\n" +
                "    {\n" +
                "      \"path\": \"relative/path/from/repo/root\",\n" +
                "      \"content\": \"full replacement file content\"\n" +
                "    }\n" +
                "  ]\n" +
                "}\n" +
                "Only edit the allowed files. Return complete file contents.";

            string response = string.Empty;
            List<ValidatorExecutionResult> validatorResults = new();
            var passed = false;

            for (var repairRound = 0; repairRound <= request.MaxRepairRounds; repairRound++)
            {
                response = _lmStudioClient.CompleteAsync(request.Model, systemPrompt, prompt, request.Temperature, request.MaxTokens)
                    .GetAwaiter()
                    .GetResult();
                File.WriteAllText(responsePath, response);

                var modelEdits = ParseModelResponse(response, task.EditableFiles);
                ApplyEdits(modelEdits, worktreeRoot);
                File.WriteAllText(appliedFilesPath, JsonSerializer.Serialize(modelEdits, JsonOptions));

                validatorResults = RunValidators(task, worktreeRoot, validatorRoot, repairRound);
                passed = validatorResults.All(x => x.Passed);

                if (passed || repairRound == request.MaxRepairRounds)
                {
                    break;
                }

                prompt = BuildRepairPrompt(task, worktreeRoot, BuildValidatorSummary(validatorResults));
            }

            var passedCount = validatorResults.Count(x => x.Passed);
            var score = validatorResults.Count == 0
                ? 0d
                : Math.Round(task.Points * passedCount / validatorResults.Count, 2);

            return new TaskRunResult
            {
                TaskId = task.Id,
                Kind = task.Kind,
                Points = task.Points,
                Score = score,
                Passed = passed,
                ShortDetail = $"{passedCount}/{validatorResults.Count} validators passed",
                AttemptNumber = attempt,
                ValidatorResults = validatorResults,
                ModelResponsePath = responsePath,
                AppliedFilesPath = appliedFilesPath
            };
        }

        private static TaskRunResult ChooseBetter(TaskRunResult? current, TaskRunResult candidate)
        {
            if (current is null)
            {
                return candidate;
            }

            if (candidate.Passed && !current.Passed)
            {
                return candidate;
            }

            return candidate.Score > current.Score ? candidate : current;
        }

        private static void PrepareWorkspace(TaskDefinition task, string projectRoot, string worktreeRoot)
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

        private static void EnsureClientNodeModules(string repoRoot, string worktreeRoot)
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

        private static string BuildAnalysisPrompt(TaskDefinition task, string worktreeRoot)
        {
            var builder = new StringBuilder();
            builder.AppendLine(task.Prompt.Trim());
            builder.AppendLine();
            builder.AppendLine("Repository context:");

            foreach (var file in task.ContextFiles)
            {
                var path = Path.Combine(worktreeRoot, file);
                builder.AppendLine($"FILE: {file}");
                builder.AppendLine("```");
                builder.AppendLine(File.ReadAllText(path));
                builder.AppendLine("```");
                builder.AppendLine();
            }

            return builder.ToString();
        }

        private static string BuildPatchPrompt(TaskDefinition task, string worktreeRoot)
        {
            var builder = new StringBuilder();
            builder.AppendLine(task.Prompt.Trim());
            builder.AppendLine();
            builder.AppendLine("Allowed files:");

            foreach (var file in task.EditableFiles)
            {
                builder.AppendLine($"- {file}");
            }

            builder.AppendLine();
            builder.AppendLine("Current files:");

            foreach (var file in task.EditableFiles)
            {
                var path = Path.Combine(worktreeRoot, file);
                builder.AppendLine($"FILE: {file}");
                builder.AppendLine("```");
                builder.AppendLine(File.ReadAllText(path));
                builder.AppendLine("```");
                builder.AppendLine();
            }

            return builder.ToString();
        }

        private static string BuildRepairPrompt(TaskDefinition task, string worktreeRoot, string validatorSummary)
        {
            var builder = new StringBuilder();
            builder.AppendLine(task.Prompt.Trim());
            builder.AppendLine();
            builder.AppendLine("The previous attempt failed validation.");
            builder.AppendLine("Validation output:");
            builder.AppendLine("```");
            builder.AppendLine(validatorSummary);
            builder.AppendLine("```");
            builder.AppendLine();
            builder.AppendLine("Current file state:");

            foreach (var file in task.EditableFiles)
            {
                var path = Path.Combine(worktreeRoot, file);
                builder.AppendLine($"FILE: {file}");
                builder.AppendLine("```");
                builder.AppendLine(File.ReadAllText(path));
                builder.AppendLine("```");
                builder.AppendLine();
            }

            return builder.ToString();
        }

        private static ModelEditResponse ParseModelResponse(string response, IReadOnlyCollection<string> editableFiles)
        {
            var json = JsonExtraction.ExtractJsonObject(response);
            var modelResponse = JsonSerializer.Deserialize<ModelEditResponse>(json, JsonOptions)
                ?? throw new InvalidOperationException("Model returned empty JSON.");

            if (modelResponse.Files.Count == 0)
            {
                throw new InvalidOperationException("Model returned no files.");
            }

            foreach (var file in modelResponse.Files)
            {
                if (!editableFiles.Contains(file.Path, StringComparer.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"Model attempted to edit non-allowed file: {file.Path}");
                }
            }

            return modelResponse;
        }

        private static void ApplyEdits(ModelEditResponse modelResponse, string worktreeRoot)
        {
            foreach (var file in modelResponse.Files)
            {
                var fullPath = Path.Combine(worktreeRoot, file.Path);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
                File.WriteAllText(fullPath, file.Content);
            }
        }

        private List<ValidatorExecutionResult> RunValidators(TaskDefinition task, string worktreeRoot, string validatorRoot, int repairRound)
        {
            var results = new List<ValidatorExecutionResult>();

            for (var index = 0; index < task.ValidatorCommands.Count; index++)
            {
                var validator = task.ValidatorCommands[index];
                var workingDirectory = Path.Combine(worktreeRoot, validator.WorkingDirectory);
                var logPath = Path.Combine(validatorRoot, $"repair-{repairRound}-validator-{index + 1}.log");
                results.Add(_commandRunner.Run(workingDirectory, validator.Command, validator.TimeoutSeconds, logPath));
            }

            return results;
        }

        private static string BuildValidatorSummary(IEnumerable<ValidatorExecutionResult> validatorResults)
        {
            var builder = new StringBuilder();
            foreach (var result in validatorResults)
            {
                builder.AppendLine($"Command: {result.Command}");
                builder.AppendLine($"Passed: {result.Passed}");
                builder.AppendLine(File.Exists(result.LogPath)
                    ? File.ReadAllText(result.LogPath)
                    : "No log available.");
                builder.AppendLine();
            }

            return builder.ToString();
        }
    }
}
