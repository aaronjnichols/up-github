using System.Text.Json;
using ClosedXML.Excel;
using UnifiedPlatform.TextExtraction.Core.Services;

namespace UnifiedPlatform.Test.TextExtractionCore;

[TestClass]
public class DualRunDiffServiceTests
{
    [TestMethod]
    public async Task CompareAsync_WhenArtifactsMatch_SummaryPasses()
    {
        var root = Path.Combine(Path.GetTempPath(), "up-dual-diff-pass-" + Guid.NewGuid().ToString("N"));
        var legacyDirectory = Path.Combine(root, "legacy");
        var nativeDirectory = Path.Combine(root, "native");
        var outputDirectory = Path.Combine(root, "out");
        Directory.CreateDirectory(legacyDirectory);
        Directory.CreateDirectory(nativeDirectory);
        Directory.CreateDirectory(outputDirectory);

        try
        {
            WriteCommonArtifacts(legacyDirectory, parsedValue: "A");
            WriteCommonArtifacts(nativeDirectory, parsedValue: "A");

            var summary = await DualRunDiffService.CompareAsync(legacyDirectory, nativeDirectory, outputDirectory);

            Assert.IsTrue(summary.Pass);
            Assert.AreEqual(0, summary.UnexpectedDiffs.Count);
            Assert.IsTrue(File.Exists(Path.Combine(outputDirectory, "dual_run_diff_summary.json")));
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
    public async Task CompareAsync_WhenParsedOutputDiffers_SummaryFails()
    {
        var root = Path.Combine(Path.GetTempPath(), "up-dual-diff-fail-" + Guid.NewGuid().ToString("N"));
        var legacyDirectory = Path.Combine(root, "legacy");
        var nativeDirectory = Path.Combine(root, "native");
        var outputDirectory = Path.Combine(root, "out");
        Directory.CreateDirectory(legacyDirectory);
        Directory.CreateDirectory(nativeDirectory);
        Directory.CreateDirectory(outputDirectory);

        try
        {
            WriteCommonArtifacts(legacyDirectory, parsedValue: "A");
            WriteCommonArtifacts(nativeDirectory, parsedValue: "B");

            var summary = await DualRunDiffService.CompareAsync(legacyDirectory, nativeDirectory, outputDirectory);

            Assert.IsFalse(summary.Pass);
            Assert.IsTrue(summary.UnexpectedDiffs.Any(diff => diff.Artifact == "parsed_output.json"));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    private static void WriteCommonArtifacts(string directory, string parsedValue)
    {
        var parsedPayload = new
        {
            schema_version = "1.0",
            parcel_id = "P-1",
            records = new[]
            {
                new
                {
                    instrument = parsedValue,
                    reception = "1"
                }
            }
        };

        File.WriteAllText(Path.Combine(directory, "parsed_output.json"), JsonSerializer.Serialize(parsedPayload));
        File.WriteAllText(Path.Combine(directory, "runsheet.csv"), "Instrument,Book\r\nA,\r\n");

        using (var workbook = new XLWorkbook())
        {
            var worksheet = workbook.Worksheets.Add("Runsheet");
            worksheet.Cell(1, 1).Value = "Instrument";
            worksheet.Cell(1, 2).Value = "Book";
            worksheet.Cell(2, 1).Value = "A";
            workbook.SaveAs(Path.Combine(directory, "runsheet.xlsx"));
        }
    }
}
