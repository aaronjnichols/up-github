using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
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

        private static readonly JsonSerializerOptions EventJsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly LmStudioClient _lmStudioClient;
        private readonly GitWorktreeManager _git;
        private readonly PowerShellCommandRunner _commandRunner;
        private readonly VisionTaskExecutor _visionTaskExecutor;

        public TaskRunner(
            LmStudioClient lmStudioClient,
            GitWorktreeManager git,
            PowerShellCommandRunner commandRunner)
        {
            _lmStudioClient = lmStudioClient;
            _git = git;
            _commandRunner = commandRunner;
            _visionTaskExecutor = new VisionTaskExecutor(
                _lmStudioClient,
                new VisionBenchmarkLoader(),
                new VisionScoringService());
        }

        public EvalRunReport Run(EvalRunRequest request, Action<RunEvent>? onProgress = null, CancellationToken cancellationToken = default)
        {
            var startedAt = DateTimeOffset.Now;
            var revision = _git.GetHeadRevision();
            var createdWorktrees = new List<string>();
            var runId = Path.GetFileName(request.RunDirectory);
            Directory.CreateDirectory(request.RunDirectory);
            using var eventWriter = new EventLogWriter(Path.Combine(request.RunDirectory, "reports", "events.jsonl"));

            void Emit(RunEvent runEvent)
            {
                eventWriter.Write(runEvent);
                onProgress?.Invoke(runEvent);
            }

            var report = new EvalRunReport
            {
                RunId = runId,
                Model = request.Model,
                Endpoint = _lmStudioClient.Endpoint,
                Attempts = request.Attempts,
                MaxRepairRounds = request.MaxRepairRounds,
                RepositoryRevision = revision,
                SelectedTaskCount = request.Tasks.Count,
                SuiteTaskCount = request.SuiteTaskCount,
                IsFullSuite = request.Tasks.Count == request.SuiteTaskCount,
                StartedAt = startedAt
            };

            Emit(new RunEvent
            {
                EventType = RunEventType.RunStarted,
                Timestamp = startedAt,
                RunId = runId,
                Model = request.Model,
                Detail = _lmStudioClient.Endpoint,
                TotalTasks = request.Tasks.Count,
                Status = TaskRunStatus.Preparing,
                TaskCatalog = request.Tasks.Select((task, index) => new TaskListItem
                {
                    TaskId = task.Id,
                    Title = task.Title,
                    Kind = task.Kind,
                    Category = task.Category,
                    Points = task.Points,
                    QueueIndex = index + 1
                }).ToList()
            });

            for (var taskIndex = 0; taskIndex < request.Tasks.Count; taskIndex++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var task = request.Tasks[taskIndex];
                Emit(CreateTaskEvent(runId, request.Model, task, taskIndex + 1, request.Tasks.Count, 0, 0, "queued", "queued for execution", TaskRunStatus.Queued));
                try
                {
                    var bestResult = RunTaskWithAttempts(request, task, taskIndex + 1, revision, createdWorktrees, Emit, cancellationToken);
                    report.TaskResults.Add(bestResult);
                }
                catch (OperationCanceledException)
                {
                    CleanupCreatedWorktrees(createdWorktrees);
                    Emit(new RunEvent
                    {
                        EventType = RunEventType.RunCancelled,
                        Timestamp = DateTimeOffset.Now,
                        RunId = runId,
                        Model = request.Model,
                        Detail = "Run cancelled. Cleaning up worktrees.",
                        TotalTasks = request.Tasks.Count,
                        Status = TaskRunStatus.Cancelled
                    });
                    throw;
                }
                catch (Exception ex)
                {
                    CleanupCreatedWorktrees(createdWorktrees);
                    Emit(new RunEvent
                    {
                        EventType = RunEventType.RunFailed,
                        Timestamp = DateTimeOffset.Now,
                        RunId = runId,
                        Model = request.Model,
                        Detail = ex.Message,
                        TotalTasks = request.Tasks.Count,
                        Status = TaskRunStatus.Failed
                    });
                    throw;
                }
            }

            report.FinishedAt = DateTimeOffset.Now;
            report.TotalScore = report.TaskResults.Sum(x => x.Score);
            report.TotalPossibleScore = report.TaskResults.Sum(x => x.Points);
            report.BinaryTasks = report.TaskResults.Count(x => x.UsesBinaryPassFail());
            report.BinaryPasses = report.TaskResults.Count(x => x.UsesBinaryPassFail() && x.Passed);
            report.PassedTasks = report.BinaryPasses;
            report.PatchTasks = report.TaskResults.Count(x => x.IsKind(TaskKinds.Patch));
            report.PatchPasses = report.TaskResults.Count(x => x.IsKind(TaskKinds.Patch) && x.Passed);
            report.PatchScore = report.TaskResults.Where(x => x.IsKind(TaskKinds.Patch)).Sum(x => x.Score);
            report.PatchPossibleScore = report.TaskResults.Where(x => x.IsKind(TaskKinds.Patch)).Sum(x => x.Points);
            report.AnalysisScore = report.TaskResults.Where(x => x.IsKind(TaskKinds.Analysis)).Sum(x => x.Score);
            report.AnalysisPossibleScore = report.TaskResults.Where(x => x.IsKind(TaskKinds.Analysis)).Sum(x => x.Points);
            report.VisionTasks = report.TaskResults.Count(x => x.IsKind(TaskKinds.VisionExtraction));
            report.VisionScore = report.TaskResults.Where(x => x.IsKind(TaskKinds.VisionExtraction)).Sum(x => x.Score);
            report.VisionPossibleScore = report.TaskResults.Where(x => x.IsKind(TaskKinds.VisionExtraction)).Sum(x => x.Points);
            report.NormalizedOverallScore = Normalize(report.TotalScore, report.TotalPossibleScore);
            report.TaskPassRate = Normalize(report.BinaryPasses, report.BinaryTasks);
            report.PatchPassRate = Normalize(report.PatchPasses, report.PatchTasks);
            report.AnalysisNormalizedScore = Normalize(report.AnalysisScore, report.AnalysisPossibleScore);
            report.PatchNormalizedScore = Normalize(report.PatchScore, report.PatchPossibleScore);
            report.VisionNormalizedScore = Normalize(report.VisionScore, report.VisionPossibleScore);
            report.AverageTaskScore = report.TaskResults.Count == 0 ? 0 : Math.Round(report.TaskResults.Average(x => Normalize(x.Score, x.Points)), 1);
            report.PromptTokens = report.TaskResults.Sum(x => x.PromptTokens);
            report.CompletionTokens = report.TaskResults.Sum(x => x.CompletionTokens);
            report.TotalTokens = report.TaskResults.Sum(x => x.TotalTokens);
            report.AverageTokensPerSecond = CalculateAverageTokensPerSecond(report.TaskResults);
            report.PeakTokensPerSecond = report.TaskResults.Count == 0 ? 0 : Math.Round(report.TaskResults.Max(x => x.TokensPerSecond), 2);
            report.ElapsedSeconds = Math.Round((report.FinishedAt - report.StartedAt).TotalSeconds, 2);
            report.ScorePerSecond = report.ElapsedSeconds <= 0 ? 0 : Math.Round(report.NormalizedOverallScore / report.ElapsedSeconds, 3);
            report.ScorePer1kTokens = report.TotalTokens <= 0 ? 0 : Math.Round(report.NormalizedOverallScore / report.TotalTokens * 1000, 3);
            report.Grade = GetGrade(report.NormalizedOverallScore);
            report.HasFailures = report.TaskResults.Any(x => !x.ExecutionSucceeded || (x.UsesBinaryPassFail() && !x.Passed));

            Emit(new RunEvent
            {
                EventType = RunEventType.RunCompleted,
                Timestamp = report.FinishedAt,
                RunId = runId,
                Model = request.Model,
                Detail = $"Run finished with {report.BinaryPasses}/{report.BinaryTasks} binary tasks passing.",
                TotalTasks = request.Tasks.Count,
                Status = report.HasFailures ? TaskRunStatus.Failed : TaskRunStatus.Passed,
                Score = report.NormalizedOverallScore
            });

            return report;
        }

        private TaskRunResult RunTaskWithAttempts(
            EvalRunRequest request,
            TaskDefinition task,
            int taskNumber,
            string revision,
            ICollection<string> createdWorktrees,
            Action<RunEvent> emit,
            CancellationToken cancellationToken)
        {
            TaskRunResult? best = null;

            for (var attempt = 1; attempt <= request.Attempts; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var attemptStartedAt = DateTimeOffset.Now;
                var usesWorktree = task.UsesGitWorktree();
                var worktreeRoot = usesWorktree
                    ? Path.Combine(request.RunDirectory, "w", $"t{taskNumber}-a{attempt}")
                    : string.Empty;
                var artifactRoot = Path.Combine(request.RunDirectory, "artifacts", task.Id, $"attempt-{attempt}");
                Directory.CreateDirectory(artifactRoot);

                if (usesWorktree)
                {
                    emit(CreateTaskEvent(Path.GetFileName(request.RunDirectory), request.Model, task, taskNumber, request.Tasks.Count, attempt, 0, "preparing", "creating isolated git worktree", TaskRunStatus.Preparing));
                    _git.CreateWorktree(worktreeRoot, revision);
                    createdWorktrees.Add(worktreeRoot);
                }
                else
                {
                    emit(CreateTaskEvent(Path.GetFileName(request.RunDirectory), request.Model, task, taskNumber, request.Tasks.Count, attempt, 0, "preparing", "preparing direct task execution", TaskRunStatus.Preparing));
                }

                try
                {
                    var result = task.IsKind(TaskKinds.Analysis)
                        ? RunAnalysisTask(request, task, taskNumber, attempt, worktreeRoot, artifactRoot, emit, cancellationToken)
                        : task.IsKind(TaskKinds.VisionExtraction)
                            ? _visionTaskExecutor.Execute(request, task, taskNumber, attempt, artifactRoot, emit, cancellationToken)
                            : RunPatchTask(request, task, taskNumber, attempt, worktreeRoot, artifactRoot, emit, cancellationToken);

                    result.WorktreePath = worktreeRoot;
                    best = ChooseBetter(best, result);
                    if (usesWorktree && request.CleanupWorktrees)
                    {
                        emit(CreateTaskEvent(Path.GetFileName(request.RunDirectory), request.Model, task, taskNumber, request.Tasks.Count, attempt, 0, "cleaning", "removing worktree", TaskRunStatus.Cleaning));
                        _git.RemoveWorktree(worktreeRoot);
                        createdWorktrees.Remove(worktreeRoot);
                    }

                    emit(CreateTaskEvent(
                        Path.GetFileName(request.RunDirectory),
                        request.Model,
                        task,
                        taskNumber,
                        request.Tasks.Count,
                        attempt,
                        result.RepairRoundsUsed,
                        result.ExecutionSucceeded
                            ? result.UsesContinuousScoring() ? "scored" : result.Passed ? "passed" : "failed"
                            : "failed",
                        result.ShortDetail,
                        result.ExecutionSucceeded ? TaskRunStatus.Passed : TaskRunStatus.Failed,
                        result.Score,
                        result.UsesBinaryPassFail() ? result.Passed : null));

                    if (result.ExecutionSucceeded && result.UsesBinaryPassFail() && result.Passed)
                    {
                        break;
                    }
                }
                catch (OperationCanceledException)
                {
                    if (usesWorktree && request.CleanupWorktrees && createdWorktrees.Contains(worktreeRoot, StringComparer.OrdinalIgnoreCase))
                    {
                        emit(CreateTaskEvent(Path.GetFileName(request.RunDirectory), request.Model, task, taskNumber, request.Tasks.Count, attempt, 0, "cleaning", "removing worktree", TaskRunStatus.Cleaning));
                        _git.RemoveWorktree(worktreeRoot);
                        createdWorktrees.Remove(worktreeRoot);
                    }

                    throw;
                }
                catch (Exception ex)
                {
                    if (usesWorktree && request.CleanupWorktrees && createdWorktrees.Contains(worktreeRoot, StringComparer.OrdinalIgnoreCase))
                    {
                        emit(CreateTaskEvent(Path.GetFileName(request.RunDirectory), request.Model, task, taskNumber, request.Tasks.Count, attempt, 0, "cleaning", "removing worktree", TaskRunStatus.Cleaning));
                        _git.RemoveWorktree(worktreeRoot);
                        createdWorktrees.Remove(worktreeRoot);
                    }

                    var failedResult = CreateTaskErrorResult(task, attempt, worktreeRoot, artifactRoot, attemptStartedAt, ex);
                    best = ChooseBetter(best, failedResult);
                    emit(CreateTaskEvent(
                        Path.GetFileName(request.RunDirectory),
                        request.Model,
                        task,
                        taskNumber,
                        request.Tasks.Count,
                        attempt,
                        0,
                        "failed",
                        failedResult.ShortDetail,
                        TaskRunStatus.Failed,
                        failedResult.Score,
                        false));
                }
            }

            return best ?? throw new InvalidOperationException($"Task {task.Id} did not produce a result.");
        }

        private TaskRunResult RunAnalysisTask(
            EvalRunRequest request,
            TaskDefinition task,
            int taskNumber,
            int attempt,
            string worktreeRoot,
            string artifactRoot,
            Action<RunEvent> emit,
            CancellationToken cancellationToken)
        {
            var taskStartedAt = DateTimeOffset.Now;
            var prompt = BuildAnalysisPrompt(task, worktreeRoot);
            var promptPreview = CreatePreview(prompt);
            var promptPath = WritePromptArtifact(artifactRoot, 0, prompt);
            var requestTimeout = TimeSpan.FromMinutes(task.RequestTimeoutMinutes ?? request.RequestTimeoutMinutes);

            emit(new RunEvent
            {
                EventType = RunEventType.ModelRequestStarted,
                Timestamp = DateTimeOffset.Now,
                RunId = Path.GetFileName(request.RunDirectory),
                Model = request.Model,
                TaskId = task.Id,
                TaskTitle = task.Title,
                Kind = task.Kind,
                Category = task.Category,
                Points = task.Points,
                QueueIndex = taskNumber,
                TotalTasks = request.Tasks.Count,
                Attempt = attempt,
                Stage = "prompting",
                Detail = "waiting for model response",
                Status = TaskRunStatus.Prompting,
                PromptPreview = promptPreview,
                PromptArtifactPath = promptPath,
                ArtifactPath = promptPath
            });

            var completion = _lmStudioClient.CompleteAsync(
                    request.Model,
                    "You are being evaluated on repository comprehension. Answer directly and cite file paths when helpful.",
                    prompt,
                    task.Temperature ?? request.Temperature,
                    task.MaxTokens ?? request.MaxTokens,
                    requestTimeout,
                    cancellationToken)
                .GetAwaiter()
                .GetResult();
            var response = completion.Content;
            var responsePreview = CreatePreview(response);

            var responsePath = Path.Combine(artifactRoot, "response.txt");
            File.WriteAllText(responsePath, response);
            WriteCompletionMetrics(artifactRoot, 0, completion);

            emit(new RunEvent
            {
                EventType = RunEventType.ModelRequestCompleted,
                Timestamp = DateTimeOffset.Now,
                RunId = Path.GetFileName(request.RunDirectory),
                Model = request.Model,
                TaskId = task.Id,
                TaskTitle = task.Title,
                Kind = task.Kind,
                Category = task.Category,
                Points = task.Points,
                QueueIndex = taskNumber,
                TotalTasks = request.Tasks.Count,
                Attempt = attempt,
                Stage = "prompting",
                Detail = $"response received in {completion.CompletionSeconds:F1}s",
                Status = TaskRunStatus.Prompting,
                PromptPreview = promptPreview,
                PromptArtifactPath = promptPath,
                ResponsePreview = responsePreview,
                ArtifactPath = responsePath,
                Request = CreateRequestTelemetry(completion)
            });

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
            var finishedAt = DateTimeOffset.Now;

            return new TaskRunResult
            {
                TaskId = task.Id,
                Title = task.Title,
                Category = task.Category,
                Kind = task.Kind,
                ScoringMode = task.ResolveScoringMode(),
                Points = task.Points,
                Score = score,
                Passed = requiredHits == task.RequiredTerms.Count,
                ScoreOnly = false,
                ExecutionSucceeded = true,
                ShortDetail = $"{requiredHits}/{task.RequiredTerms.Count} required terms",
                AttemptNumber = attempt,
                RepairRoundsUsed = 0,
                ModelResponsePath = responsePath,
                PromptTokens = completion.PromptTokens,
                CompletionTokens = completion.CompletionTokens,
                TotalTokens = completion.TotalTokens,
                TokensPerSecond = completion.TokensPerSecond,
                CompletionSeconds = completion.CompletionSeconds,
                StartedAt = taskStartedAt,
                FinishedAt = finishedAt
            };
        }

        private TaskRunResult RunPatchTask(
            EvalRunRequest request,
            TaskDefinition task,
            int taskNumber,
            int attempt,
            string worktreeRoot,
            string artifactRoot,
            Action<RunEvent> emit,
            CancellationToken cancellationToken)
        {
            var taskStartedAt = DateTimeOffset.Now;
            PatchTaskSupport.PrepareWorkspace(task, request.ProjectRoot, worktreeRoot);
            PatchTaskSupport.EnsureClientNodeModules(request.RepoRoot, worktreeRoot);
            var responsePath = Path.Combine(artifactRoot, "response.txt");
            var appliedFilesPath = Path.Combine(artifactRoot, "applied-files.json");
            var validatorRoot = Path.Combine(artifactRoot, "validators");
            Directory.CreateDirectory(validatorRoot);
            var validatorWrapperPath = Path.Combine(request.ProjectRoot, "Scripts", "validators", "Invoke-ValidatorWrapper.ps1");
            var requestTimeout = TimeSpan.FromMinutes(task.RequestTimeoutMinutes ?? request.RequestTimeoutMinutes);

            var prompt = BuildPatchPrompt(task, worktreeRoot);
            var systemPrompt =
                "You are being evaluated on software maintenance. Return valid JSON only.\n" +
                "Schema:\n" +
                "{\n" +
                "  \"summary\": \"brief string\",\n" +
                "  \"files\": [\n" +
                "    {\n" +
                "      \"path\": \"relative/path-from-repo-root\",\n" +
                "      \"content\": \"full replacement file content\"\n" +
                "    }\n" +
                "  ]\n" +
                "}\n" +
                "Only edit the allowed files. Return complete file contents.";

            string response = string.Empty;
            List<ValidatorExecutionResult> validatorResults = new();
            var passed = false;
            var promptTokens = 0;
            var completionTokens = 0;
            var totalTokens = 0;
            var completionSeconds = 0d;
            var peakTokensPerSecond = 0d;
            var repairRoundsUsed = 0;

            for (var repairRound = 0; repairRound <= request.MaxRepairRounds; repairRound++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                repairRoundsUsed = repairRound;
                var promptPreview = CreatePreview(prompt);
                var promptPath = WritePromptArtifact(artifactRoot, repairRound, prompt);
                emit(new RunEvent
                {
                    EventType = RunEventType.ModelRequestStarted,
                    Timestamp = DateTimeOffset.Now,
                    RunId = Path.GetFileName(request.RunDirectory),
                    Model = request.Model,
                    TaskId = task.Id,
                    TaskTitle = task.Title,
                    Kind = task.Kind,
                    Category = task.Category,
                    Points = task.Points,
                    QueueIndex = taskNumber,
                    TotalTasks = request.Tasks.Count,
                    Attempt = attempt,
                    RepairRound = repairRound,
                    Stage = repairRound == 0 ? "prompting" : "repairing",
                    Detail = repairRound == 0 ? "waiting for model response" : "requesting a repair attempt",
                    Status = repairRound == 0 ? TaskRunStatus.Prompting : TaskRunStatus.Repairing,
                    PromptPreview = promptPreview,
                    PromptArtifactPath = promptPath,
                    ArtifactPath = promptPath
                });

                var completion = _lmStudioClient.CompleteAsync(
                        request.Model,
                        systemPrompt,
                        prompt,
                        task.Temperature ?? request.Temperature,
                        task.MaxTokens ?? request.MaxTokens,
                        requestTimeout,
                        cancellationToken)
                    .GetAwaiter()
                    .GetResult();
                response = completion.Content;
                promptTokens += completion.PromptTokens;
                completionTokens += completion.CompletionTokens;
                totalTokens += completion.TotalTokens;
                completionSeconds += completion.CompletionSeconds;
                peakTokensPerSecond = Math.Max(peakTokensPerSecond, completion.TokensPerSecond);
                File.WriteAllText(responsePath, response);
                WriteCompletionMetrics(artifactRoot, repairRound, completion);

                var responsePreview = CreatePreview(response);
                emit(new RunEvent
                {
                    EventType = RunEventType.ModelRequestCompleted,
                    Timestamp = DateTimeOffset.Now,
                    RunId = Path.GetFileName(request.RunDirectory),
                    Model = request.Model,
                    TaskId = task.Id,
                    TaskTitle = task.Title,
                    Kind = task.Kind,
                    Category = task.Category,
                    Points = task.Points,
                    QueueIndex = taskNumber,
                    TotalTasks = request.Tasks.Count,
                    Attempt = attempt,
                    RepairRound = repairRound,
                    Stage = repairRound == 0 ? "prompting" : "repairing",
                    Detail = $"response received in {completion.CompletionSeconds:F1}s",
                    Status = repairRound == 0 ? TaskRunStatus.Prompting : TaskRunStatus.Repairing,
                    PromptPreview = promptPreview,
                    PromptArtifactPath = promptPath,
                    ResponsePreview = responsePreview,
                    ArtifactPath = responsePath,
                    Request = CreateRequestTelemetry(completion)
                });

                string? parseFailure = null;

                try
                {
                    var modelEdits = ParseModelResponse(response, task.EditableFiles);
                    ApplyEdits(modelEdits, worktreeRoot);
                    File.WriteAllText(appliedFilesPath, JsonSerializer.Serialize(modelEdits, JsonOptions));
                }
                catch (Exception ex) when (ex is InvalidOperationException or JsonException)
                {
                    parseFailure = ex.Message;
                }

                if (!string.IsNullOrWhiteSpace(parseFailure))
                {
                    validatorResults = CreateResponseFormatFailure(validatorRoot, repairRound, parseFailure);
                    passed = false;
                    emit(new RunEvent
                    {
                        EventType = RunEventType.ModelResponseRejected,
                        Timestamp = DateTimeOffset.Now,
                        RunId = Path.GetFileName(request.RunDirectory),
                        Model = request.Model,
                        TaskId = task.Id,
                        TaskTitle = task.Title,
                        Kind = task.Kind,
                        Category = task.Category,
                        Points = task.Points,
                        QueueIndex = taskNumber,
                        TotalTasks = request.Tasks.Count,
                        Attempt = attempt,
                        RepairRound = repairRound,
                        Stage = "repairing",
                        Detail = parseFailure,
                        Status = TaskRunStatus.Repairing,
                        ResponsePreview = responsePreview,
                        ValidatorPreview = parseFailure,
                        ArtifactPath = validatorResults[0].LogPath
                    });

                    if (repairRound == request.MaxRepairRounds)
                    {
                        break;
                    }

                    prompt = BuildRepairPrompt(task, worktreeRoot, BuildValidatorSummary(validatorResults));
                    continue;
                }

                emit(CreateTaskEvent(Path.GetFileName(request.RunDirectory), request.Model, task, taskNumber, request.Tasks.Count, attempt, repairRound, "validating", "running validators", TaskRunStatus.Validating));
                validatorResults = PatchTaskSupport.RunValidators(
                    task,
                    worktreeRoot,
                    validatorRoot,
                    repairRound,
                    validatorWrapperPath,
                    _commandRunner,
                    cancellationToken,
                    (validatorIndex, validator, telemetry) =>
                    {
                        emit(new RunEvent
                        {
                            EventType = RunEventType.ValidatorStarted,
                            Timestamp = DateTimeOffset.Now,
                            RunId = Path.GetFileName(request.RunDirectory),
                            Model = request.Model,
                            TaskId = task.Id,
                            TaskTitle = task.Title,
                            Kind = task.Kind,
                            Category = task.Category,
                            Points = task.Points,
                            QueueIndex = taskNumber,
                            TotalTasks = request.Tasks.Count,
                            Attempt = attempt,
                            RepairRound = repairRound,
                            Stage = "validating",
                            Detail = $"validator {validatorIndex + 1}/{task.ValidatorCommands.Count} started",
                            Status = TaskRunStatus.Validating,
                            ValidatorPreview = telemetry.OutputPreview,
                            ArtifactPath = telemetry.LogPath,
                            Validator = telemetry
                        });
                    },
                    (validatorIndex, validator, telemetry) =>
                    {
                        emit(new RunEvent
                        {
                            EventType = RunEventType.TaskStatusChanged,
                            Timestamp = DateTimeOffset.Now,
                            RunId = Path.GetFileName(request.RunDirectory),
                            Model = request.Model,
                            TaskId = task.Id,
                            TaskTitle = task.Title,
                            Kind = task.Kind,
                            Category = task.Category,
                            Points = task.Points,
                            QueueIndex = taskNumber,
                            TotalTasks = request.Tasks.Count,
                            Attempt = attempt,
                            RepairRound = repairRound,
                            Stage = "validating",
                            Detail = $"validator {validatorIndex + 1}/{task.ValidatorCommands.Count}: {telemetry.Command} • {telemetry.ProgressDetail}",
                            Status = TaskRunStatus.Validating,
                            ValidatorPreview = telemetry.OutputPreview,
                            ArtifactPath = telemetry.LogPath,
                            Validator = telemetry
                        });
                    });
                foreach (var validatorResult in validatorResults)
                {
                    emit(new RunEvent
                    {
                        EventType = RunEventType.ValidatorCompleted,
                        Timestamp = validatorResult.FinishedAt == default ? DateTimeOffset.Now : validatorResult.FinishedAt,
                        RunId = Path.GetFileName(request.RunDirectory),
                        Model = request.Model,
                        TaskId = task.Id,
                        TaskTitle = task.Title,
                        Kind = task.Kind,
                        Category = task.Category,
                        Points = task.Points,
                        QueueIndex = taskNumber,
                        TotalTasks = request.Tasks.Count,
                        Attempt = attempt,
                        RepairRound = repairRound,
                        Stage = "validating",
                        Detail = validatorResult.Command,
                        Status = TaskRunStatus.Validating,
                        ValidatorPreview = validatorResult.OutputPreview,
                        ArtifactPath = validatorResult.LogPath,
                        Validator = CreateValidatorTelemetry(validatorResult)
                    });
                }

                passed = validatorResults.All(x => x.Passed);

                if (passed || repairRound == request.MaxRepairRounds)
                {
                    break;
                }

                prompt = BuildRepairPrompt(task, worktreeRoot, BuildValidatorSummary(validatorResults));
            }

            var passedCount = validatorResults.Count(x => x.Passed);
            var score = validatorResults.Count == 0 ? 0d : Math.Round(task.Points * passedCount / validatorResults.Count, 2);
            var finishedAt = DateTimeOffset.Now;

            return new TaskRunResult
            {
                TaskId = task.Id,
                Title = task.Title,
                Category = task.Category,
                Kind = task.Kind,
                ScoringMode = task.ResolveScoringMode(),
                Points = task.Points,
                Score = score,
                Passed = passed,
                ScoreOnly = false,
                ExecutionSucceeded = true,
                ShortDetail = $"{passedCount}/{validatorResults.Count} validators passed",
                AttemptNumber = attempt,
                RepairRoundsUsed = repairRoundsUsed,
                ValidatorResults = validatorResults,
                ModelResponsePath = responsePath,
                AppliedFilesPath = appliedFilesPath,
                PromptTokens = promptTokens,
                CompletionTokens = completionTokens,
                TotalTokens = totalTokens,
                TokensPerSecond = peakTokensPerSecond,
                CompletionSeconds = Math.Round(completionSeconds, 2),
                StartedAt = taskStartedAt,
                FinishedAt = finishedAt
            };
        }

        private static RunEvent CreateTaskEvent(
            string runId,
            string model,
            TaskDefinition task,
            int taskNumber,
            int totalTasks,
            int attempt,
            int repairRound,
            string stage,
            string detail,
            TaskRunStatus status,
            double? score = null,
            bool? passed = null)
            => new()
            {
                EventType = RunEventType.TaskStatusChanged,
                Timestamp = DateTimeOffset.Now,
                RunId = runId,
                Model = model,
                TaskId = task.Id,
                TaskTitle = task.Title,
                Kind = task.Kind,
                Category = task.Category,
                Points = task.Points,
                QueueIndex = taskNumber,
                TotalTasks = totalTasks,
                Attempt = attempt,
                RepairRound = repairRound,
                Stage = stage,
                Detail = detail,
                Status = status,
                Score = score,
                Passed = passed
            };

        private void CleanupCreatedWorktrees(IEnumerable<string> createdWorktrees)
        {
            foreach (var worktree in createdWorktrees.Distinct(StringComparer.OrdinalIgnoreCase).ToList())
            {
                try
                {
                    _git.RemoveWorktree(worktree);
                }
                catch
                {
                }
            }

            try
            {
                _git.PruneWorktrees();
            }
            catch
            {
            }
        }

        private static TaskRunResult ChooseBetter(TaskRunResult? current, TaskRunResult candidate)
        {
            if (current is null)
            {
                return candidate;
            }

            if (candidate.ExecutionSucceeded && !current.ExecutionSucceeded)
            {
                return candidate;
            }

            if (candidate.UsesBinaryPassFail() && candidate.Passed && (!current.ExecutionSucceeded || !current.UsesBinaryPassFail() || !current.Passed))
            {
                return candidate;
            }

            return candidate.Score > current.Score ? candidate : current;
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

            if (task.ContextFiles.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine("Reference context:");

                foreach (var file in task.ContextFiles)
                {
                    var path = Path.Combine(worktreeRoot, file);
                    builder.AppendLine($"FILE: {file}");
                    builder.AppendLine("```");
                    builder.AppendLine(File.ReadAllText(path));
                    builder.AppendLine("```");
                    builder.AppendLine();
                }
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

        private static string BuildValidatorSummary(IEnumerable<ValidatorExecutionResult> validatorResults)
        {
            var builder = new StringBuilder();
            foreach (var result in validatorResults)
            {
                builder.AppendLine($"Command: {result.Command}");
                builder.AppendLine($"Passed: {result.Passed}");
                builder.AppendLine(File.Exists(result.LogPath) ? File.ReadAllText(result.LogPath) : "No log available.");
                builder.AppendLine();
            }

            return builder.ToString();
        }

        private static List<ValidatorExecutionResult> CreateResponseFormatFailure(string validatorRoot, int repairRound, string message)
        {
            var logPath = Path.Combine(validatorRoot, $"repair-{repairRound}-response-format.log");
            File.WriteAllText(logPath, message);
            var now = DateTimeOffset.Now;
            return new List<ValidatorExecutionResult>
            {
                new()
                {
                    Command = "model-response-json",
                    ExitCode = -1,
                    Passed = false,
                    LogPath = logPath,
                    StartedAt = now,
                    FinishedAt = now,
                    DurationSeconds = 0,
                    OutputPreview = CreatePreview(message)
                }
            };
        }

        private static TaskRunResult CreateTaskErrorResult(
            TaskDefinition task,
            int attempt,
            string worktreeRoot,
            string artifactRoot,
            DateTimeOffset startedAt,
            Exception ex)
        {
            var finishedAt = DateTimeOffset.Now;
            var logPath = Path.Combine(artifactRoot, "task-error.log");
            File.WriteAllText(logPath, ex.ToString());
            var message = ex.GetBaseException().Message.Replace("\r\n", " ", StringComparison.Ordinal).Trim();
            var detail = message.Length <= 160 ? message : message[..160] + "...";

            return new TaskRunResult
            {
                TaskId = task.Id,
                Title = task.Title,
                Category = task.Category,
                Kind = task.Kind,
                ScoringMode = task.ResolveScoringMode(),
                Points = task.Points,
                Score = 0,
                Passed = false,
                ScoreOnly = task.UsesContinuousScoring(),
                ExecutionSucceeded = false,
                ShortDetail = detail,
                AttemptNumber = attempt,
                RepairRoundsUsed = 0,
                WorktreePath = worktreeRoot,
                ModelResponsePath = logPath,
                PromptTokens = 0,
                CompletionTokens = 0,
                TotalTokens = 0,
                TokensPerSecond = 0,
                CompletionSeconds = Math.Round((finishedAt - startedAt).TotalSeconds, 2),
                StartedAt = startedAt,
                FinishedAt = finishedAt
            };
        }

        private static double Normalize(double numerator, double denominator)
            => denominator <= 0 ? 0 : Math.Round(numerator / denominator * 100, 1);

        private static double CalculateAverageTokensPerSecond(IEnumerable<TaskRunResult> results)
        {
            var withTokens = results.Where(x => x.TokensPerSecond > 0).ToList();
            return withTokens.Count == 0 ? 0 : Math.Round(withTokens.Average(x => x.TokensPerSecond), 2);
        }

        private static void WriteCompletionMetrics(string artifactRoot, int round, LlmCompletionResult completion)
        {
            var metricsDirectory = Path.Combine(artifactRoot, "metrics");
            Directory.CreateDirectory(metricsDirectory);
            var path = Path.Combine(metricsDirectory, $"completion-{round + 1}.json");
            File.WriteAllText(path, JsonSerializer.Serialize(completion, JsonOptions));
        }

        private static string WritePromptArtifact(string artifactRoot, int round, string prompt)
        {
            var promptsDirectory = Path.Combine(artifactRoot, "prompts");
            Directory.CreateDirectory(promptsDirectory);
            var path = Path.Combine(promptsDirectory, $"prompt-{round + 1}.txt");
            File.WriteAllText(path, prompt);
            return path;
        }

        private static string GetGrade(double normalizedScore)
            => normalizedScore switch
            {
                >= 97 => "A+",
                >= 93 => "A",
                >= 90 => "A-",
                >= 87 => "B+",
                >= 83 => "B",
                >= 80 => "B-",
                >= 77 => "C+",
                >= 73 => "C",
                >= 70 => "C-",
                >= 67 => "D+",
                >= 63 => "D",
                >= 60 => "D-",
                _ => "F"
            };

        private static RequestTelemetry CreateRequestTelemetry(LlmCompletionResult completion)
            => new()
            {
                StartedAt = completion.StartedAt,
                FinishedAt = completion.FinishedAt,
                LatencySeconds = completion.CompletionSeconds,
                PromptTokens = completion.PromptTokens,
                CompletionTokens = completion.CompletionTokens,
                TotalTokens = completion.TotalTokens,
                TokensPerSecond = completion.TokensPerSecond,
                PromptCharacters = completion.PromptCharacters,
                PromptLines = completion.PromptLines,
                ResponseCharacters = completion.ResponseCharacters,
                ResponseLines = completion.ResponseLines
            };

        private static ValidatorTelemetry CreateValidatorTelemetry(ValidatorExecutionResult result)
            => new()
            {
                DisplayName = result.DisplayName,
                Family = result.Family,
                Command = result.Command,
                WorkingDirectory = result.WorkingDirectory,
                TimeoutSeconds = result.TimeoutSeconds,
                Phase = result.Phase,
                Subcommand = result.Subcommand,
                LastOutputAt = result.LastOutputAt,
                SilentSeconds = result.SilentSeconds,
                ExpectedPhases = result.ExpectedPhases,
                IsRunning = false,
                Passed = result.Passed,
                ExitCode = result.ExitCode,
                StartedAt = result.StartedAt,
                FinishedAt = result.FinishedAt,
                DurationSeconds = result.DurationSeconds,
                LogPath = result.LogPath,
                ProgressDetail = result.Passed ? "passed" : "failed",
                OutputPreview = result.OutputPreview
            };

        private static string CreatePreview(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var normalized = value.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
            const int maxLength = 420;
            const int maxLines = 12;
            var lines = normalized.Split('\n').Take(maxLines).ToArray();
            var preview = string.Join(Environment.NewLine, lines);
            if (preview.Length > maxLength)
            {
                preview = preview[..maxLength];
            }

            return preview.Length == normalized.Length ? preview : preview.TrimEnd() + Environment.NewLine + "...";
        }

        private sealed class EventLogWriter : IDisposable
        {
            private readonly StreamWriter _writer;

            public EventLogWriter(string path)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                _writer = new StreamWriter(path, append: false, Encoding.UTF8);
            }

            public void Write(RunEvent runEvent)
            {
                _writer.WriteLine(JsonSerializer.Serialize(runEvent, EventJsonOptions));
                _writer.Flush();
            }

            public void Dispose()
            {
                _writer.Dispose();
            }
        }
    }
}
