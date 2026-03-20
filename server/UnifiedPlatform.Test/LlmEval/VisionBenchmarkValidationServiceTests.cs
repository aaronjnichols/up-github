using System.Text.Json;
using UnifiedPlatform.LlmEval.Models;
using UnifiedPlatform.LlmEval.Services;

namespace UnifiedPlatform.Test.LlmEval;

[TestClass]
public class VisionBenchmarkValidationServiceTests
{
    [TestMethod]
    public void Validate_WhenTruthValueTypeIsInvalid_FailsValidation()
    {
        var root = Path.Combine(Path.GetTempPath(), "llmeval-validation-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var imagePath = Path.Combine(root, "doc-001-page-001.png");
        File.WriteAllBytes(imagePath, Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO7Z5J8AAAAASUVORK5CYII="));

        try
        {
            var benchmark = CreateBenchmark();
            var dataset = new VisionDatasetManifest
            {
                BenchmarkId = benchmark.BenchmarkId,
                DefaultImageRoot = ".",
                Cases =
                [
                    new VisionCaseDefinition
                    {
                        CaseId = "doc-001",
                        Images = ["doc-001-page-001.png"],
                        Truth = new Dictionary<string, JsonElement>
                        {
                            ["bookNumber"] = VisionScoringService.CreateJsonElement(new[] { "123" }),
                            ["pageNumber"] = VisionScoringService.CreateJsonElement("456"),
                            ["grantors"] = VisionScoringService.CreateJsonElement(new[] { "John Smith" }),
                            ["grantees"] = VisionScoringService.CreateJsonElement(new[] { "Acme Title Company LLC" })
                        }
                    }
                ]
            };

            var validator = new VisionBenchmarkValidationService(new VisionScoringService());
            var summary = validator.Validate(benchmark, dataset, root);

            Assert.IsFalse(summary.Passed);
            Assert.AreEqual(0d, summary.SelfScore, 0.0001d);
            Assert.IsTrue(summary.Issues.Any(issue => issue.Contains("invalid truth", StringComparison.OrdinalIgnoreCase)));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    private static VisionBenchmarkDefinition CreateBenchmark()
        => new()
        {
            BenchmarkId = "validation-benchmark",
            Title = "Validation benchmark",
            Fields =
            [
                new VisionFieldDefinition { Name = "bookNumber", OutputType = "string", Matcher = "normalized-string", Normalizers = ["trim"], Weight = 1 },
                new VisionFieldDefinition { Name = "pageNumber", OutputType = "string", Matcher = "normalized-string", Normalizers = ["trim"], Weight = 1 },
                new VisionFieldDefinition { Name = "grantors", OutputType = "string[]", Matcher = "unordered-string-set-f1", Normalizers = ["trim"], Weight = 1 },
                new VisionFieldDefinition { Name = "grantees", OutputType = "string[]", Matcher = "unordered-string-set-f1", Normalizers = ["trim"], Weight = 1 }
            ]
        };
}
