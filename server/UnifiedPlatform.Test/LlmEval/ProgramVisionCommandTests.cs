using UnifiedPlatform.LlmEval.Models;
using LlmEvalCliOptions = UnifiedPlatform.LlmEval.CliOptions;
using LlmEvalProgram = UnifiedPlatform.LlmEval.Program;

namespace UnifiedPlatform.Test.LlmEval;

[TestClass]
public class ProgramVisionCommandTests
{
    [TestMethod]
    public void ResolveVisionValidationTasks_WhenAdHocPathsAreProvided_PrefersThemOverSuiteTasks()
    {
        var currentDirectory = Path.Combine(Path.GetTempPath(), "llmeval-program-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(currentDirectory);

        try
        {
            var options = new LlmEvalCliOptions
            {
                VisionBenchmarkPath = @"benchmarks\custom-benchmark.json",
                VisionDatasetPath = @"datasets\custom-dataset.json"
            };
            var suite = new TaskSuiteDefinition
            {
                Tasks =
                [
                    new TaskDefinition
                    {
                        Id = "vision-title-research-v1",
                        Kind = TaskKinds.VisionExtraction,
                        BenchmarkPath = "Assets/Vision/title-research-v1/benchmark.json",
                        DatasetPath = "Assets/Vision/title-research-v1/dataset.json"
                    }
                ]
            };

            var selectedTasks = LlmEvalProgram.ResolveVisionValidationTasks(options, suite, currentDirectory);

            Assert.AreEqual(1, selectedTasks.Count);
            Assert.AreEqual("ad-hoc-vision-benchmark", selectedTasks[0].Id);
            Assert.AreEqual(Path.Combine(currentDirectory, "benchmarks", "custom-benchmark.json"), selectedTasks[0].BenchmarkPath);
            Assert.AreEqual(Path.Combine(currentDirectory, "datasets", "custom-dataset.json"), selectedTasks[0].DatasetPath);
        }
        finally
        {
            Directory.Delete(currentDirectory, true);
        }
    }

    [TestMethod]
    public void ResolveRunTasks_WhenAdHocVisionPathsAreProvided_ReturnsSyntheticVisionTask()
    {
        var currentDirectory = Path.Combine(Path.GetTempPath(), "llmeval-program-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(currentDirectory);

        try
        {
            var options = new LlmEvalCliOptions
            {
                VisionBenchmarkPath = @"benchmarks\custom-benchmark.json",
                VisionDatasetPath = @"datasets\custom-dataset.json"
            };
            var suite = new TaskSuiteDefinition
            {
                Tasks =
                [
                    new TaskDefinition
                    {
                        Id = "client-task",
                        Kind = TaskKinds.Patch
                    }
                ]
            };

            var selectedTasks = LlmEvalProgram.ResolveRunTasks(options, suite, currentDirectory);

            Assert.AreEqual(1, selectedTasks.Count);
            Assert.AreEqual("ad-hoc-vision-run", selectedTasks[0].Id);
            Assert.AreEqual(TaskKinds.VisionExtraction, selectedTasks[0].Kind);
            Assert.AreEqual(TaskExecutionModes.Direct, selectedTasks[0].ExecutionMode);
            Assert.AreEqual(TaskScoringModes.ContinuousScore, selectedTasks[0].ScoringMode);
        }
        finally
        {
            Directory.Delete(currentDirectory, true);
        }
    }

    [TestMethod]
    public void ResolveRunTasks_WhenNoExplicitSelection_UsesOnlyDefaultRunTasks()
    {
        var suite = new TaskSuiteDefinition
        {
            Tasks =
            [
                new TaskDefinition
                {
                    Id = "fixture-task",
                    Kind = TaskKinds.VisionExtraction,
                    IncludeInDefaultRun = true
                },
                new TaskDefinition
                {
                    Id = "local-runsheet-task",
                    Kind = TaskKinds.VisionExtraction,
                    IncludeInDefaultRun = false
                }
            ]
        };

        var selectedTasks = LlmEvalProgram.ResolveRunTasks(new LlmEvalCliOptions(), suite, Directory.GetCurrentDirectory());

        Assert.AreEqual(1, selectedTasks.Count);
        Assert.AreEqual("fixture-task", selectedTasks[0].Id);
    }

    [TestMethod]
    public void ResolveVisionValidationTasks_WhenNoExplicitSelection_UsesOnlyDefaultRunVisionTasks()
    {
        var suite = new TaskSuiteDefinition
        {
            Tasks =
            [
                new TaskDefinition
                {
                    Id = "fixture-vision-task",
                    Kind = TaskKinds.VisionExtraction,
                    IncludeInDefaultRun = true
                },
                new TaskDefinition
                {
                    Id = "local-runsheet-task",
                    Kind = TaskKinds.VisionExtraction,
                    IncludeInDefaultRun = false
                },
                new TaskDefinition
                {
                    Id = "patch-task",
                    Kind = TaskKinds.Patch,
                    IncludeInDefaultRun = true
                }
            ]
        };

        var selectedTasks = LlmEvalProgram.ResolveVisionValidationTasks(new LlmEvalCliOptions(), suite, Directory.GetCurrentDirectory());

        Assert.AreEqual(1, selectedTasks.Count);
        Assert.AreEqual("fixture-vision-task", selectedTasks[0].Id);
    }

    [TestMethod]
    public void ResolveUserPath_UsesCurrentWorkingDirectoryForRelativePaths()
    {
        var currentDirectory = Path.Combine(Path.GetTempPath(), "llmeval-program-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(currentDirectory, "server", "UnifiedPlatform.LlmEval", "Assets"));

        try
        {
            var resolved = LlmEvalProgram.ResolveUserPath(currentDirectory, @"server\UnifiedPlatform.LlmEval\Assets\benchmark.json", "benchmark");

            Assert.AreEqual(
                Path.Combine(currentDirectory, "server", "UnifiedPlatform.LlmEval", "Assets", "benchmark.json"),
                resolved);
        }
        finally
        {
            Directory.Delete(currentDirectory, true);
        }
    }

    [TestMethod]
    public void ResolveUserPath_ExpandsEnvironmentVariablesBeforeResolving()
    {
        var currentDirectory = Path.Combine(Path.GetTempPath(), "llmeval-program-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(currentDirectory);
        var originalValue = Environment.GetEnvironmentVariable("LLM_EVAL_TEST_ROOT");

        try
        {
            var expandedRoot = Path.Combine(currentDirectory, "external-root");
            Directory.CreateDirectory(expandedRoot);
            Environment.SetEnvironmentVariable("LLM_EVAL_TEST_ROOT", expandedRoot);

            var resolved = LlmEvalProgram.ResolveUserPath(currentDirectory, @"%LLM_EVAL_TEST_ROOT%\dataset.local.json", "dataset");

            Assert.AreEqual(Path.Combine(expandedRoot, "dataset.local.json"), resolved);
        }
        finally
        {
            Environment.SetEnvironmentVariable("LLM_EVAL_TEST_ROOT", originalValue);
            Directory.Delete(currentDirectory, true);
        }
    }

    [TestMethod]
    public void CreatePortableVisionImageRoot_ReturnsRelativePathFromDatasetDirectory()
    {
        var root = Path.Combine(Path.GetTempPath(), "llmeval-program-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            var datasetPath = Path.Combine(root, "server", "UnifiedPlatform.LlmEval", "Assets", "Vision", "title-research-v1", "dataset.json");
            Directory.CreateDirectory(Path.GetDirectoryName(datasetPath)!);
            var imageRoot = Path.Combine(root, "server", "UnifiedPlatform.LlmEval", "Assets", "Vision", "title-research-v1", "fixtures", "images");
            Directory.CreateDirectory(imageRoot);

            var relative = LlmEvalProgram.CreatePortableVisionImageRoot(datasetPath, imageRoot);

            Assert.AreEqual(Path.Combine("fixtures", "images"), relative);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void ResolveDefaultVisionOutputPath_PrefersDatasetLocalWhenExampleExists()
    {
        var root = Path.Combine(Path.GetTempPath(), "llmeval-program-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            var benchmarkPath = Path.Combine(root, "benchmark.json");
            File.WriteAllText(benchmarkPath, "{}");
            File.WriteAllText(Path.Combine(root, "dataset.local.example.json"), "{}");

            var outputPath = LlmEvalProgram.ResolveDefaultVisionOutputPath(benchmarkPath);

            Assert.AreEqual(Path.Combine(root, "dataset.local.json"), outputPath);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void ResolveDefaultVisionOutputPath_FallsBackToDatasetJsonWhenNoLocalExampleExists()
    {
        var root = Path.Combine(Path.GetTempPath(), "llmeval-program-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            var benchmarkPath = Path.Combine(root, "benchmark.json");
            File.WriteAllText(benchmarkPath, "{}");

            var outputPath = LlmEvalProgram.ResolveDefaultVisionOutputPath(benchmarkPath);

            Assert.AreEqual(Path.Combine(root, "dataset.json"), outputPath);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
