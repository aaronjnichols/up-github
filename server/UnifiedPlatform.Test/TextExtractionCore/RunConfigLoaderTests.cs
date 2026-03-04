using UnifiedPlatform.TextExtraction.Core.Configuration;
using UnifiedPlatform.TextExtraction.Core.Models;

namespace UnifiedPlatform.Test.TextExtractionCore;

[TestClass]
public class RunConfigLoaderTests
{
    [TestMethod]
    public void LoadAndApplyToOptions_MapsRunsheetAndModelFields()
    {
        var root = Path.Combine(Path.GetTempPath(), "up-config-loader-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var imageDirectory = Path.Combine(root, "images");
        Directory.CreateDirectory(imageDirectory);
        var outputDirectory = Path.Combine(root, "artifacts");
        var systemPromptPath = Path.Combine(root, "system.md");
        var taskPromptPath = Path.Combine(root, "task.md");
        var configPath = Path.Combine(root, "runsheet.yaml");

        var envVarName = "UP_TEST_TEXT_EXTRACTION_API_KEY";
        var envVarPrevious = Environment.GetEnvironmentVariable(envVarName);

        try
        {
            File.WriteAllText(systemPromptPath, "system prompt");
            File.WriteAllText(taskPromptPath, "task prompt");
            Environment.SetEnvironmentVariable(envVarName, "from-env");

            var imageDirectoryForYaml = imageDirectory.Replace("\\", "/", StringComparison.Ordinal);
            var outputDirectoryForYaml = outputDirectory.Replace("\\", "/", StringComparison.Ordinal);
            var systemPromptPathForYaml = systemPromptPath.Replace("\\", "/", StringComparison.Ordinal);
            var taskPromptPathForYaml = taskPromptPath.Replace("\\", "/", StringComparison.Ordinal);

            var yaml = $$"""
runsheet:
  images_glob: '{{imageDirectoryForYaml}}/*.png'
  output_dir: '{{outputDirectoryForYaml}}'
  system_prompt_path: '{{systemPromptPathForYaml}}'
  task_prompt_path: '{{taskPromptPathForYaml}}'
model:
  adapter: google_genai
  endpoint: https://example.invalid
  api_key_env: {{envVarName}}
  model_id: gemini-2.5-flash
  response_format: json_schema
  reasoning_effort: high
  max_pages_per_request: 3
  merge_strategy: deterministic_v1
  timeout_s: 45
  max_tokens: 777
  temperature: 0.7
  image_oversize_policy: skip_with_error
  image_optimization_scope: always_standardize
  image_max_bytes: 54321
""";

            File.WriteAllText(configPath, yaml);

            var loaded = RunConfigLoader.Load(configPath);
            Assert.IsTrue(loaded.IsSuccess);
            Assert.IsNotNull(loaded.Value);

            var defaults = new TextExtractionRunOptions();
            var applied = RunConfigLoader.ApplyToOptions(defaults, loaded.Value!);

            Assert.AreEqual(Path.GetFullPath(imageDirectory), applied.InputDirectory);
            Assert.AreEqual(Path.GetFullPath(outputDirectory), applied.OutputDirectory);
            Assert.AreEqual(Path.GetFullPath(systemPromptPath), applied.SystemPromptPath);
            Assert.AreEqual(Path.GetFullPath(taskPromptPath), applied.TaskPromptPath);

            Assert.AreEqual("google_genai", applied.Adapter);
            Assert.AreEqual("https://example.invalid", applied.Url);
            Assert.AreEqual("gemini-2.5-flash", applied.ModelId);
            Assert.AreEqual("from-env", applied.ApiKey);
            Assert.AreEqual("json_schema", applied.ResponseFormat);
            Assert.AreEqual("high", applied.ReasoningEffort);
            Assert.AreEqual(3, applied.MaxPagesPerRequest);
            Assert.AreEqual("deterministic_v1", applied.MergeStrategy);
            Assert.AreEqual(45, applied.RequestTimeoutSeconds);
            Assert.AreEqual(777, applied.MaxTokens);
            Assert.AreEqual(0.7, applied.Temperature);
            Assert.AreEqual("skip_with_error", applied.ImageOversizePolicy);
            Assert.AreEqual("always_standardize", applied.ImageOptimizationScope);
            Assert.AreEqual(54321, applied.ImageMaxBytes);
        }
        finally
        {
            Environment.SetEnvironmentVariable(envVarName, envVarPrevious);
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [TestMethod]
    public void Load_WhenConfigMissing_ReturnsValidationFailure()
    {
        var missingPath = Path.Combine(Path.GetTempPath(), "up-config-missing-" + Guid.NewGuid().ToString("N"), "missing.yaml");
        var result = RunConfigLoader.Load(missingPath);

        Assert.IsFalse(result.IsSuccess);
        Assert.IsNotNull(result.Error);
        StringAssert.Contains(result.Error!.Description, "Config file not found:");
    }
}
