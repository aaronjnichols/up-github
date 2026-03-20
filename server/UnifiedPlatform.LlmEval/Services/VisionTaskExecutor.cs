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
    internal sealed class VisionTaskExecutor
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true
        };

        private readonly LmStudioClient _lmStudioClient;
        private readonly VisionBenchmarkLoader _loader;
        private readonly VisionScoringService _scoringService;

        public VisionTaskExecutor(
            LmStudioClient lmStudioClient,
            VisionBenchmarkLoader loader,
            VisionScoringService scoringService)
        {
            _lmStudioClient = lmStudioClient;
            _loader = loader;
            _scoringService = scoringService;
        }

        public TaskRunResult Execute(
            EvalRunRequest request,
            TaskDefinition task,
            int taskNumber,
            int attempt,
            string artifactRoot,
            Action<RunEvent> emit,
            CancellationToken cancellationToken)
        {
            var taskStartedAt = DateTimeOffset.Now;
            var benchmarkPath = ResolveTaskPath(request.ProjectRoot, task.BenchmarkPath, "benchmarkPath", task.Id);
            var datasetPath = ResolveTaskPath(request.ProjectRoot, task.DatasetPath, "datasetPath", task.Id);
            var benchmark = _loader.LoadBenchmark(benchmarkPath);
            var dataset = _loader.LoadDataset(datasetPath);
            var imageRoot = ResolveImageRoot(request, datasetPath, dataset.DefaultImageRoot);
            var requestTimeout = TimeSpan.FromMinutes(task.RequestTimeoutMinutes ?? request.RequestTimeoutMinutes);
            var caseResults = new List<VisionCaseResult>();
            var promptTokens = 0;
            var completionTokens = 0;
            var totalTokens = 0;
            var completionSeconds = 0d;
            var peakTokensPerSecond = 0d;

            foreach (var visionCase in dataset.Cases)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var caseArtifactRoot = Path.Combine(artifactRoot, "cases", visionCase.CaseId);
                Directory.CreateDirectory(caseArtifactRoot);
                var prompt = BuildPrompt(task, benchmark, visionCase);
                var promptPath = Path.Combine(caseArtifactRoot, "prompt.txt");
                var responsePath = Path.Combine(caseArtifactRoot, "response.txt");
                var parsedPath = Path.Combine(caseArtifactRoot, "parsed.json");
                var scorePath = Path.Combine(caseArtifactRoot, "score.json");
                File.WriteAllText(promptPath, prompt);
                var imagePaths = visionCase.Images
                    .Select(image => Path.IsPathRooted(image) ? image : Path.Combine(imageRoot, image))
                    .ToList();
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
                    Detail = $"case {visionCase.CaseId}: waiting for model response",
                    Status = TaskRunStatus.Prompting,
                    PromptPreview = CreatePreview(prompt),
                    PromptArtifactPath = promptPath,
                    ArtifactPath = promptPath
                });

                var completion = _lmStudioClient.CompleteWithImagesAsync(
                        request.Model,
                        BuildSystemPrompt(benchmark),
                        prompt,
                        imagePaths,
                        task.Temperature ?? request.Temperature,
                        task.MaxTokens ?? request.MaxTokens,
                        requestTimeout,
                        cancellationToken,
                        BuildStructuredResponseFormat(benchmark))
                    .GetAwaiter()
                    .GetResult();

                promptTokens += completion.PromptTokens;
                completionTokens += completion.CompletionTokens;
                totalTokens += completion.TotalTokens;
                completionSeconds += completion.CompletionSeconds;
                peakTokensPerSecond = Math.Max(peakTokensPerSecond, completion.TokensPerSecond);
                File.WriteAllText(responsePath, completion.Content);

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
                    Detail = $"case {visionCase.CaseId}: response received in {completion.CompletionSeconds:F1}s",
                    Status = TaskRunStatus.Prompting,
                    PromptPreview = CreatePreview(prompt),
                    PromptArtifactPath = promptPath,
                    ResponsePreview = CreatePreview(completion.Content),
                    ArtifactPath = responsePath,
                    Request = CreateRequestTelemetry(completion)
                });

                VisionCaseResult caseResult;
                try
                {
                    var prediction = _scoringService.ParsePrediction(completion.Content, benchmark);
                    File.WriteAllText(parsedPath, _scoringService.SerializePrediction(prediction));
                    caseResult = _scoringService.ScoreCase(benchmark, visionCase.CaseId, visionCase.Truth, prediction);
                    caseResult.Images = [.. visionCase.Images];
                    caseResult.PromptPath = promptPath;
                    caseResult.ResponsePath = responsePath;
                    caseResult.ParsedPath = parsedPath;
                    caseResult.ScorePath = scorePath;
                }
                catch (Exception ex) when (ex is InvalidOperationException or JsonException)
                {
                    File.WriteAllText(parsedPath, JsonSerializer.Serialize(new { error = ex.Message }, JsonOptions));
                    caseResult = CreateParseErrorCase(benchmark, visionCase);
                    caseResult.Error = ex.Message;
                    caseResult.Images = [.. visionCase.Images];
                    caseResult.PromptPath = promptPath;
                    caseResult.ResponsePath = responsePath;
                    caseResult.ParsedPath = parsedPath;
                    caseResult.ScorePath = scorePath;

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
                        Stage = "scoring",
                        Detail = $"case {visionCase.CaseId}: {ex.Message}",
                        Status = TaskRunStatus.Validating,
                        ResponsePreview = CreatePreview(completion.Content),
                        ValidatorPreview = ex.Message,
                        ArtifactPath = parsedPath
                    });
                }

                File.WriteAllText(scorePath, JsonSerializer.Serialize(caseResult, JsonOptions));
                caseResults.Add(caseResult);
                WriteCompletionMetrics(caseArtifactRoot, completion);
            }

            var rawScore = caseResults.Count == 0 ? 0 : caseResults.Average(item => item.Score);
            var summary = new VisionTaskSummary
            {
                BenchmarkId = benchmark.BenchmarkId,
                Title = benchmark.Title,
                CaseCount = caseResults.Count,
                ParsedCases = caseResults.Count(item => item.Parsed),
                ParseErrorCases = caseResults.Count(item => !item.Parsed),
                RawScore = Math.Round(rawScore, 4),
                NormalizedScore = Math.Round(rawScore * 100, 1),
                Cases = caseResults,
                FieldAggregates = _scoringService.BuildFieldAggregates(benchmark, caseResults)
            };
            var summaryPath = Path.Combine(artifactRoot, "summary.json");
            File.WriteAllText(summaryPath, JsonSerializer.Serialize(summary, JsonOptions));

            return new TaskRunResult
            {
                TaskId = task.Id,
                Title = task.Title,
                Category = task.Category,
                Kind = task.Kind,
                ScoringMode = task.ResolveScoringMode(),
                Points = task.Points,
                Score = Math.Round(task.Points * rawScore, 2),
                Passed = true,
                ScoreOnly = task.UsesContinuousScoring(),
                ExecutionSucceeded = true,
                ShortDetail = $"{summary.CaseCount} cases • {summary.NormalizedScore:F1}% average • {summary.ParseErrorCases} parse errors",
                AttemptNumber = attempt,
                RepairRoundsUsed = 0,
                ModelResponsePath = summaryPath,
                VisionSummary = summary,
                PromptTokens = promptTokens,
                CompletionTokens = completionTokens,
                TotalTokens = totalTokens,
                TokensPerSecond = peakTokensPerSecond,
                CompletionSeconds = Math.Round(completionSeconds, 2),
                StartedAt = taskStartedAt,
                FinishedAt = DateTimeOffset.Now
            };
        }

        private static string ResolveTaskPath(string projectRoot, string? taskPath, string propertyName, string taskId)
        {
            if (string.IsNullOrWhiteSpace(taskPath))
            {
                throw new InvalidOperationException($"Vision task '{taskId}' is missing {propertyName}.");
            }

            taskPath = Environment.ExpandEnvironmentVariables(taskPath);
            return Path.GetFullPath(Path.Combine(projectRoot, taskPath));
        }

        private static string ResolveImageRoot(EvalRunRequest request, string datasetPath, string defaultImageRoot)
        {
            if (!string.IsNullOrWhiteSpace(request.VisionImageRoot))
            {
                var imageRoot = Environment.ExpandEnvironmentVariables(request.VisionImageRoot);
                return Path.IsPathRooted(imageRoot)
                    ? Path.GetFullPath(imageRoot)
                    : Path.GetFullPath(imageRoot, request.RepoRoot);
            }

            if (string.IsNullOrWhiteSpace(defaultImageRoot))
            {
                throw new InvalidOperationException("Vision dataset is missing defaultImageRoot and no --vision-image-root override was supplied.");
            }

            defaultImageRoot = Environment.ExpandEnvironmentVariables(defaultImageRoot);
            var datasetDirectory = Path.GetDirectoryName(datasetPath)
                ?? throw new InvalidOperationException($"Could not resolve dataset directory for '{datasetPath}'.");
            return Path.IsPathRooted(defaultImageRoot)
                ? defaultImageRoot
                : Path.GetFullPath(Path.Combine(datasetDirectory, defaultImageRoot));
        }

        private static string BuildPrompt(TaskDefinition task, VisionBenchmarkDefinition benchmark, VisionCaseDefinition visionCase)
        {
            var builder = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(task.Prompt))
            {
                builder.AppendLine(task.Prompt.Trim());
                builder.AppendLine();
            }

            builder.AppendLine(benchmark.PromptTemplate.Trim());
            builder.AppendLine();
            builder.AppendLine($"Document case: {visionCase.CaseId}");
            builder.AppendLine($"Page count: {visionCase.Images.Count}");
            builder.AppendLine("Review all provided page images for this one document before answering.");
            builder.AppendLine("Return JSON only with exactly these fields:");
            builder.AppendLine("{");

            for (var index = 0; index < benchmark.Fields.Count; index++)
            {
                var field = benchmark.Fields[index];
                var suffix = index == benchmark.Fields.Count - 1 ? string.Empty : ",";
                var typeLabel = field.OutputType.Equals("string[]", StringComparison.OrdinalIgnoreCase)
                    ? "[]"
                    : "null";
                builder.AppendLine($"  \"{field.Name}\": {typeLabel}{suffix}");
            }

            builder.AppendLine("}");
            builder.AppendLine();
            builder.AppendLine("Rules:");
            builder.AppendLine("- Use null for missing scalar fields.");
            builder.AppendLine("- Use [] for missing list fields.");
            builder.AppendLine("- Do not add extra properties.");
            builder.AppendLine();
            builder.AppendLine("Field instructions:");

            foreach (var field in benchmark.Fields)
            {
                builder.AppendLine($"- {field.Name}: {field.Instructions}");
            }

            return builder.ToString();
        }

        private static string BuildSystemPrompt(VisionBenchmarkDefinition benchmark)
            => string.IsNullOrWhiteSpace(benchmark.SystemPrompt)
                ? "You are being evaluated on multimodal document extraction. Return valid JSON only."
                : benchmark.SystemPrompt.Trim();

        private static object BuildStructuredResponseFormat(VisionBenchmarkDefinition benchmark)
            => new
            {
                type = "json_schema",
                json_schema = new
                {
                    name = SanitizeSchemaName(benchmark.BenchmarkId),
                    strict = true,
                    schema = new
                    {
                        type = "object",
                        additionalProperties = false,
                        properties = BuildSchemaProperties(benchmark),
                        required = benchmark.Fields.Select(field => field.Name).ToArray()
                    }
                }
            };

        private static Dictionary<string, object> BuildSchemaProperties(VisionBenchmarkDefinition benchmark)
            => benchmark.Fields.ToDictionary(
                field => field.Name,
                field => BuildFieldSchema(field),
                StringComparer.Ordinal);

        private static object BuildFieldSchema(VisionFieldDefinition field)
        {
            var description = string.IsNullOrWhiteSpace(field.Instructions)
                ? $"Return the value for {field.Name}."
                : field.Instructions;

            return field.OutputType.ToLowerInvariant() switch
            {
                "string" => BuildScalarSchema("string", field.Nullable, description, GetStringPattern(field)),
                "date" => BuildScalarSchema("string", field.Nullable, description, @"^\d{4}-\d{2}-\d{2}$", "date"),
                "number" => BuildScalarSchema("number", field.Nullable, description),
                "string[]" => new
                {
                    type = "array",
                    items = new
                    {
                        type = "string"
                    },
                    description
                },
                _ => throw new InvalidOperationException($"Unsupported output type '{field.OutputType}' for field '{field.Name}'.")
            };
        }

        private static Dictionary<string, object> BuildScalarSchema(
            string jsonType,
            bool nullable,
            string description,
            string? pattern = null,
            string? format = null)
        {
            var schema = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["type"] = nullable ? new object[] { jsonType, "null" } : jsonType,
                ["description"] = description
            };

            if (!string.IsNullOrWhiteSpace(pattern))
            {
                schema["pattern"] = pattern;
            }

            if (!string.IsNullOrWhiteSpace(format))
            {
                schema["format"] = format;
            }

            return schema;
        }

        private static string? GetStringPattern(VisionFieldDefinition field)
            => field.Normalizers.Any(normalizer => normalizer.Equals("digits-only", StringComparison.OrdinalIgnoreCase))
                ? @"^\d+$"
                : null;

        private static string SanitizeSchemaName(string benchmarkId)
        {
            var builder = new StringBuilder(benchmarkId.Length);
            foreach (var ch in benchmarkId)
            {
                builder.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : '_');
            }

            var sanitized = builder.ToString().Trim('_');
            return string.IsNullOrWhiteSpace(sanitized) ? "vision_extraction" : sanitized;
        }

        private static VisionCaseResult CreateParseErrorCase(VisionBenchmarkDefinition benchmark, VisionCaseDefinition visionCase)
        {
            var caseResult = new VisionCaseResult
            {
                CaseId = visionCase.CaseId,
                Parsed = false,
                Score = 0
            };

            foreach (var field in benchmark.Fields)
            {
                caseResult.Fields.Add(new VisionFieldScore
                {
                    Name = field.Name,
                    Matcher = field.Matcher,
                    OutputType = field.OutputType,
                    Weight = field.Weight,
                    Score = 0,
                    Truth = visionCase.Truth.TryGetValue(field.Name, out var truth) ? truth.Clone() : VisionScoringService.CreateJsonElement(null),
                    Prediction = VisionScoringService.CreateJsonElement(field.OutputType.Equals("string[]", StringComparison.OrdinalIgnoreCase)
                        ? Array.Empty<string>()
                        : null),
                    NormalizedTruth = visionCase.Truth.TryGetValue(field.Name, out truth) ? truth.Clone() : VisionScoringService.CreateJsonElement(null),
                    NormalizedPrediction = VisionScoringService.CreateJsonElement(field.OutputType.Equals("string[]", StringComparison.OrdinalIgnoreCase)
                        ? Array.Empty<string>()
                        : null),
                    MatchReason = "Prediction could not be parsed."
                });
            }

            return caseResult;
        }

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

        private static string CreatePreview(string text, int maxLength = 600)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
            return normalized.Length <= maxLength ? normalized : normalized[..maxLength] + "...";
        }

        private static void WriteCompletionMetrics(string artifactRoot, LlmCompletionResult completion)
        {
            var path = Path.Combine(artifactRoot, "completion-metrics.json");
            File.WriteAllText(path, JsonSerializer.Serialize(completion, JsonOptions));
        }
    }
}
