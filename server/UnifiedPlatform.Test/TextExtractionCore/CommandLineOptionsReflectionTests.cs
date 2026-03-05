using System.Reflection;
using UnifiedPlatform.TextExtraction.Core.Models;

namespace UnifiedPlatform.Test.TextExtractionCore;

[TestClass]
public class CommandLineOptionsReflectionTests
{
    [TestMethod]
    public void TryParse_ConfigThenCli_UsesCliOverrides()
    {
        var root = Path.Combine(Path.GetTempPath(), "up-cli-parse-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        var imagesDirectory = Path.Combine(root, "images");
        var configPath = Path.Combine(root, "runsheet.yaml");
        Directory.CreateDirectory(imagesDirectory);

        try
        {
            var imagesDirectoryForYaml = imagesDirectory.Replace("\\", "/", StringComparison.Ordinal);
            File.WriteAllText(configPath, $$"""
runsheet:
  images_glob: '{{imagesDirectoryForYaml}}/*.png'
model:
  endpoint: https://yaml.example.invalid
  adapter: openai_compatible
  model_id: yaml-model
  response_format: text
""");

            var result = InvokeTryParse(
                [
                    "--config", configPath,
                    "--url", "https://cli.example.invalid",
                    "--model", "cli-model",
                    "--response-format", "json_schema"
                ],
                PipelineMode.Native);

            Assert.IsTrue(result.IsSuccess, result.Error?.ToString());
            Assert.AreEqual("https://cli.example.invalid", GetStringProperty(result.Value!, "Url"));
            Assert.AreEqual("cli-model", GetStringProperty(result.Value!, "ModelId"));
            Assert.AreEqual("json_schema", GetStringProperty(result.Value!, "ResponseFormat"));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [TestMethod]
    public void TryParse_PipelineArgument_OverridesDefaultPipelineMode()
    {
        var root = Path.Combine(Path.GetTempPath(), "up-cli-pipeline-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            var result = InvokeTryParse(
                [
                    "--input-dir", root,
                    "--pipeline", "native"
                ],
                PipelineMode.Native);

            Assert.IsTrue(result.IsSuccess, result.Error?.ToString());

            var pipelineMode = result.Value!.GetType().GetProperty("PipelineMode", BindingFlags.Public | BindingFlags.Instance)?.GetValue(result.Value);
            Assert.AreEqual("Native", pipelineMode?.ToString());
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [TestMethod]
    public void TryParse_LegacyPipelineArgument_ReturnsValidationFailure()
    {
        var root = Path.Combine(Path.GetTempPath(), "up-cli-pipeline-legacy-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            var result = InvokeTryParse(
                [
                    "--input-dir", root,
                    "--pipeline", "legacy"
                ],
                PipelineMode.Native);

            Assert.IsFalse(result.IsSuccess, "Expected parse failure for removed legacy pipeline mode.");
            var description = GetErrorDescription(result.Error);
            StringAssert.Contains(description, "--pipeline must be: native.");
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [TestMethod]
    public void TryParse_InvalidNumericValue_ReturnsValidationFailure()
    {
        var root = Path.Combine(Path.GetTempPath(), "up-cli-invalid-numeric-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            var result = InvokeTryParse(
                [
                    "--input-dir", root,
                    "--max-pages-per-request", "abc"
                ],
                PipelineMode.Native);

            Assert.IsFalse(result.IsSuccess, "Expected parse failure for malformed numeric override.");
            var description = GetErrorDescription(result.Error);
            StringAssert.Contains(description, "--max-pages-per-request must be an integer.");
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [TestMethod]
    public void TryParse_MissingNumericValue_ReturnsValidationFailure()
    {
        var root = Path.Combine(Path.GetTempPath(), "up-cli-missing-numeric-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            var result = InvokeTryParse(
                [
                    "--input-dir", root,
                    "--request-timeout-seconds"
                ],
                PipelineMode.Native);

            Assert.IsFalse(result.IsSuccess, "Expected parse failure for missing numeric value.");
            var description = GetErrorDescription(result.Error);
            StringAssert.Contains(description, "--request-timeout-seconds requires an integer value.");
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    private static ParseResult InvokeTryParse(string[] args, PipelineMode defaultMode)
    {
        var commandLineOptionsType = Type.GetType("CommandLineOptions, UnifiedPlatform.TextExtraction")
            ?? throw new InvalidOperationException("CommandLineOptions type was not found.");
        var tryParse = commandLineOptionsType.GetMethod("TryParse", BindingFlags.Public | BindingFlags.Static)
            ?? throw new InvalidOperationException("CommandLineOptions.TryParse method was not found.");

        var result = tryParse.Invoke(null, [args, defaultMode])
            ?? throw new InvalidOperationException("CommandLineOptions.TryParse returned null.");

        var resultType = result.GetType();
        var isSuccess = (bool)(resultType.GetProperty("IsSuccess")?.GetValue(result) ?? false);
        object? value = null;
        object? error = null;
        if (isSuccess)
        {
            value = resultType.GetProperty("Value")?.GetValue(result);
        }
        else
        {
            error = resultType.GetProperty("Error")?.GetValue(result);
        }

        return new ParseResult
        {
            IsSuccess = isSuccess,
            Value = value,
            Error = error
        };
    }

    private static string GetStringProperty(object instance, string propertyName) =>
        instance.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance)?.GetValue(instance)?.ToString()
        ?? string.Empty;

    private static string GetErrorDescription(object? error)
    {
        if (error is null)
        {
            return string.Empty;
        }

        return error.GetType().GetProperty("Description", BindingFlags.Public | BindingFlags.Instance)?.GetValue(error)?.ToString()
            ?? error.ToString()
            ?? string.Empty;
    }

    private sealed class ParseResult
    {
        public bool IsSuccess { get; init; }
        public object? Value { get; init; }
        public object? Error { get; init; }
    }
}
