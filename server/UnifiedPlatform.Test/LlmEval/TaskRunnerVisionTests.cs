using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using UnifiedPlatform.LlmEval.Models;
using UnifiedPlatform.LlmEval.Services;

namespace UnifiedPlatform.Test.LlmEval;

[TestClass]
public class TaskRunnerVisionTests
{
    [TestMethod]
    public void Run_WhenVisionTaskUsesMultipleAttempts_KeepsBestScoredAttemptWithoutWorktree()
    {
        var root = Path.Combine(Path.GetTempPath(), "llmeval-taskrunner-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            var projectRoot = Path.Combine(root, "vision-project");
            Directory.CreateDirectory(projectRoot);
            var imageRoot = Path.Combine(projectRoot, "images");
            Directory.CreateDirectory(imageRoot);
            File.WriteAllBytes(Path.Combine(imageRoot, "doc-001-page-001.png"), Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO7Z5J8AAAAASUVORK5CYII="));
            File.WriteAllText(
                Path.Combine(projectRoot, "benchmark.json"),
                JsonSerializer.Serialize(CreateBenchmark(), new JsonSerializerOptions { WriteIndented = true }));
            File.WriteAllText(
                Path.Combine(projectRoot, "dataset.json"),
                JsonSerializer.Serialize(CreateDataset(), new JsonSerializerOptions { WriteIndented = true }));

            var runDirectory = Path.Combine(root, "run");
            var request = new EvalRunRequest(
                Directory.GetCurrentDirectory(),
                projectRoot,
                runDirectory,
                "vision-model",
                0,
                2000,
                5,
                0,
                2,
                true,
                null,
                1,
                [
                    new TaskDefinition
                    {
                        Id = "vision-ad-hoc",
                        Title = "Vision ad hoc",
                        Kind = TaskKinds.VisionExtraction,
                        ScoringMode = TaskScoringModes.ContinuousScore,
                        ExecutionMode = TaskExecutionModes.Direct,
                        Category = "vision-document",
                        Points = 10,
                        BenchmarkPath = "benchmark.json",
                        DatasetPath = "dataset.json",
                        Prompt = "Extract document fields."
                    }
                ]);

            var handler = new SequentialVisionHandler(
                """
                {
                  "bookNumber": "999",
                  "pageNumber": "000",
                  "grantors": [],
                  "grantees": []
                }
                """,
                """
                {
                  "bookNumber": "123",
                  "pageNumber": "456",
                  "grantors": ["John Smith"],
                  "grantees": ["Acme Title Company LLC"]
                }
                """);
            var client = new LmStudioClient("http://localhost:1234/v1", null, TimeSpan.FromSeconds(10), handler);
            var runner = new TaskRunner(client, new GitWorktreeManager(Directory.GetCurrentDirectory()), new PowerShellCommandRunner());

            var report = runner.Run(request);
            var result = report.TaskResults.Single();

            Assert.AreEqual(0, report.BinaryTasks);
            Assert.AreEqual(1, report.VisionTasks);
            Assert.AreEqual(100d, report.VisionNormalizedScore, 0.0001d);
            Assert.AreEqual(10d, result.Score, 0.0001d);
            Assert.AreEqual(2, result.AttemptNumber);
            Assert.AreEqual(string.Empty, result.WorktreePath);
            Assert.IsFalse(Directory.Exists(Path.Combine(runDirectory, "w")));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void Run_WhenVisionBenchmarkDefinesSystemPrompt_UsesBenchmarkSystemPrompt()
    {
        var root = Path.Combine(Path.GetTempPath(), "llmeval-taskrunner-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            var projectRoot = Path.Combine(root, "vision-project");
            Directory.CreateDirectory(projectRoot);
            var imageRoot = Path.Combine(projectRoot, "images");
            Directory.CreateDirectory(imageRoot);
            File.WriteAllBytes(Path.Combine(imageRoot, "doc-001-page-001.png"), Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO7Z5J8AAAAASUVORK5CYII="));
            var benchmark = CreateBenchmark();
            benchmark.SystemPrompt = "Benchmark system prompt.";
            File.WriteAllText(
                Path.Combine(projectRoot, "benchmark.json"),
                JsonSerializer.Serialize(benchmark, new JsonSerializerOptions { WriteIndented = true }));
            File.WriteAllText(
                Path.Combine(projectRoot, "dataset.json"),
                JsonSerializer.Serialize(CreateDataset(), new JsonSerializerOptions { WriteIndented = true }));

            var runDirectory = Path.Combine(root, "run");
            var request = new EvalRunRequest(
                Directory.GetCurrentDirectory(),
                projectRoot,
                runDirectory,
                "vision-model",
                0,
                2000,
                5,
                0,
                1,
                true,
                null,
                1,
                [
                    new TaskDefinition
                    {
                        Id = "vision-ad-hoc",
                        Title = "Vision ad hoc",
                        Kind = TaskKinds.VisionExtraction,
                        ScoringMode = TaskScoringModes.ContinuousScore,
                        ExecutionMode = TaskExecutionModes.Direct,
                        Category = "vision-document",
                        Points = 10,
                        BenchmarkPath = "benchmark.json",
                        DatasetPath = "dataset.json"
                    }
                ]);

            var handler = new SequentialVisionHandler(
                """
                {
                  "bookNumber": "123",
                  "pageNumber": "456",
                  "grantors": ["John Smith"],
                  "grantees": ["Acme Title Company LLC"]
                }
                """);
            var client = new LmStudioClient("http://localhost:1234/v1", null, TimeSpan.FromSeconds(10), handler);
            var runner = new TaskRunner(client, new GitWorktreeManager(Directory.GetCurrentDirectory()), new PowerShellCommandRunner());

            _ = runner.Run(request);

            using var requestBody = JsonDocument.Parse(handler.LastRequestBody);
            var messages = requestBody.RootElement.GetProperty("messages");

            Assert.AreEqual("Benchmark system prompt.", messages[0].GetProperty("content").GetString());
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void Run_WhenVisionFieldsRequireNormalization_UsesStructuredSchemaPatterns()
    {
        var root = Path.Combine(Path.GetTempPath(), "llmeval-taskrunner-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            var projectRoot = Path.Combine(root, "vision-project");
            Directory.CreateDirectory(projectRoot);
            var imageRoot = Path.Combine(projectRoot, "images");
            Directory.CreateDirectory(imageRoot);
            File.WriteAllBytes(Path.Combine(imageRoot, "doc-001-page-001.png"), Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO7Z5J8AAAAASUVORK5CYII="));
            File.WriteAllText(
                Path.Combine(projectRoot, "benchmark.json"),
                JsonSerializer.Serialize(CreateNormalizedBenchmark(), new JsonSerializerOptions { WriteIndented = true }));
            File.WriteAllText(
                Path.Combine(projectRoot, "dataset.json"),
                JsonSerializer.Serialize(CreateNormalizedDataset(), new JsonSerializerOptions { WriteIndented = true }));

            var runDirectory = Path.Combine(root, "run");
            var request = new EvalRunRequest(
                Directory.GetCurrentDirectory(),
                projectRoot,
                runDirectory,
                "vision-model",
                0,
                2000,
                5,
                0,
                1,
                true,
                null,
                1,
                [
                    new TaskDefinition
                    {
                        Id = "vision-ad-hoc",
                        Title = "Vision ad hoc",
                        Kind = TaskKinds.VisionExtraction,
                        ScoringMode = TaskScoringModes.ContinuousScore,
                        ExecutionMode = TaskExecutionModes.Direct,
                        Category = "vision-document",
                        Points = 10,
                        BenchmarkPath = "benchmark.json",
                        DatasetPath = "dataset.json"
                    }
                ]);

            var handler = new SequentialVisionHandler(
                """
                {
                  "bookNumber": "123",
                  "documentDate": "1978-04-12"
                }
                """);
            var client = new LmStudioClient("http://localhost:1234/v1", null, TimeSpan.FromSeconds(10), handler);
            var runner = new TaskRunner(client, new GitWorktreeManager(Directory.GetCurrentDirectory()), new PowerShellCommandRunner());

            _ = runner.Run(request);

            using var requestBody = JsonDocument.Parse(handler.LastRequestBody);
            var properties = requestBody.RootElement
                .GetProperty("response_format")
                .GetProperty("json_schema")
                .GetProperty("schema")
                .GetProperty("properties");

            Assert.AreEqual(@"^\d+$", properties.GetProperty("bookNumber").GetProperty("pattern").GetString());
            Assert.AreEqual(@"^\d{4}-\d{2}-\d{2}$", properties.GetProperty("documentDate").GetProperty("pattern").GetString());
            Assert.AreEqual("date", properties.GetProperty("documentDate").GetProperty("format").GetString());
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void Run_WhenDatasetImageRootUsesEnvironmentVariable_ExpandsItBeforeLoadingImages()
    {
        var root = Path.Combine(Path.GetTempPath(), "llmeval-taskrunner-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var originalValue = Environment.GetEnvironmentVariable("LLM_EVAL_TEST_IMAGE_ROOT");

        try
        {
            var projectRoot = Path.Combine(root, "vision-project");
            Directory.CreateDirectory(projectRoot);
            var imageRoot = Path.Combine(root, "external-images");
            Directory.CreateDirectory(imageRoot);
            File.WriteAllBytes(Path.Combine(imageRoot, "doc-001-page-001.png"), Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO7Z5J8AAAAASUVORK5CYII="));

            Environment.SetEnvironmentVariable("LLM_EVAL_TEST_IMAGE_ROOT", imageRoot);

            var dataset = CreateDataset();
            dataset.DefaultImageRoot = "%LLM_EVAL_TEST_IMAGE_ROOT%";

            File.WriteAllText(
                Path.Combine(projectRoot, "benchmark.json"),
                JsonSerializer.Serialize(CreateBenchmark(), new JsonSerializerOptions { WriteIndented = true }));
            File.WriteAllText(
                Path.Combine(projectRoot, "dataset.json"),
                JsonSerializer.Serialize(dataset, new JsonSerializerOptions { WriteIndented = true }));

            var runDirectory = Path.Combine(root, "run");
            var request = new EvalRunRequest(
                Directory.GetCurrentDirectory(),
                projectRoot,
                runDirectory,
                "vision-model",
                0,
                2000,
                5,
                0,
                1,
                true,
                null,
                1,
                [
                    new TaskDefinition
                    {
                        Id = "vision-ad-hoc",
                        Title = "Vision ad hoc",
                        Kind = TaskKinds.VisionExtraction,
                        ScoringMode = TaskScoringModes.ContinuousScore,
                        ExecutionMode = TaskExecutionModes.Direct,
                        Category = "vision-document",
                        Points = 10,
                        BenchmarkPath = "benchmark.json",
                        DatasetPath = "dataset.json"
                    }
                ]);

            var handler = new SequentialVisionHandler(
                """
                {
                  "bookNumber": "123",
                  "pageNumber": "456",
                  "grantors": ["John Smith"],
                  "grantees": ["Acme Title Company LLC"]
                }
                """);
            var client = new LmStudioClient("http://localhost:1234/v1", null, TimeSpan.FromSeconds(10), handler);
            var runner = new TaskRunner(client, new GitWorktreeManager(Directory.GetCurrentDirectory()), new PowerShellCommandRunner());

            var report = runner.Run(request);

            Assert.AreEqual(100d, report.VisionNormalizedScore, 0.0001d);
        }
        finally
        {
            Environment.SetEnvironmentVariable("LLM_EVAL_TEST_IMAGE_ROOT", originalValue);
            Directory.Delete(root, true);
        }
    }

    private static VisionBenchmarkDefinition CreateBenchmark()
        => new()
        {
            BenchmarkId = "task-runner-vision",
            Title = "Task runner vision",
            PromptTemplate = "Return the requested fields.",
            Fields =
            [
                new VisionFieldDefinition { Name = "bookNumber", OutputType = "string", Matcher = "normalized-string", Normalizers = ["trim"], Weight = 1 },
                new VisionFieldDefinition { Name = "pageNumber", OutputType = "string", Matcher = "normalized-string", Normalizers = ["trim"], Weight = 1 },
                new VisionFieldDefinition { Name = "grantors", OutputType = "string[]", Matcher = "unordered-string-set-f1", Normalizers = ["trim", "lowercase"], Weight = 1 },
                new VisionFieldDefinition { Name = "grantees", OutputType = "string[]", Matcher = "unordered-string-set-f1", Normalizers = ["trim", "lowercase"], Weight = 1 }
            ]
        };

    private static VisionDatasetManifest CreateDataset()
        => new()
        {
            BenchmarkId = "task-runner-vision",
            DefaultImageRoot = "images",
            Cases =
            [
                new VisionCaseDefinition
                {
                    CaseId = "doc-001",
                    Images = ["doc-001-page-001.png"],
                    Truth = new Dictionary<string, JsonElement>
                    {
                        ["bookNumber"] = VisionScoringService.CreateJsonElement("123"),
                        ["pageNumber"] = VisionScoringService.CreateJsonElement("456"),
                        ["grantors"] = VisionScoringService.CreateJsonElement(new[] { "John Smith" }),
                        ["grantees"] = VisionScoringService.CreateJsonElement(new[] { "Acme Title Company LLC" })
                    }
                }
            ]
        };

    private static VisionBenchmarkDefinition CreateNormalizedBenchmark()
        => new()
        {
            BenchmarkId = "task-runner-vision-normalized",
            Title = "Task runner vision normalized",
            PromptTemplate = "Return the requested fields.",
            Fields =
            [
                new VisionFieldDefinition { Name = "bookNumber", OutputType = "string", Nullable = true, Matcher = "normalized-string", Normalizers = ["trim", "digits-only"], Weight = 1 },
                new VisionFieldDefinition { Name = "documentDate", OutputType = "date", Nullable = true, Matcher = "normalized-date", Normalizers = ["trim"], Weight = 1 }
            ]
        };

    private static VisionDatasetManifest CreateNormalizedDataset()
        => new()
        {
            BenchmarkId = "task-runner-vision-normalized",
            DefaultImageRoot = "images",
            Cases =
            [
                new VisionCaseDefinition
                {
                    CaseId = "doc-001",
                    Images = ["doc-001-page-001.png"],
                    Truth = new Dictionary<string, JsonElement>
                    {
                        ["bookNumber"] = VisionScoringService.CreateJsonElement("123"),
                        ["documentDate"] = VisionScoringService.CreateJsonElement("1978-04-12")
                    }
                }
            ]
        };

    private sealed class SequentialVisionHandler(params string[] payloads) : HttpMessageHandler
    {
        private readonly Queue<string> _payloads = new(payloads);
        public string LastRequestBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            var payload = _payloads.Dequeue();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    $$"""
                    {
                      "choices": [
                        {
                          "message": {
                            "content": {{JsonSerializer.Serialize(payload)}}
                          }
                        }
                      ],
                      "usage": {
                        "prompt_tokens": 30,
                        "completion_tokens": 20,
                        "total_tokens": 50
                      }
                    }
                    """,
                    Encoding.UTF8,
                    "application/json")
            };
        }
    }
}
