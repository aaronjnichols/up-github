using ClosedXML.Excel;
using UnifiedPlatform.TextExtraction.Core.Services;

namespace UnifiedPlatform.Test.TextExtractionCore;

[TestClass]
public class RunsheetExporterTests
{
    [TestMethod]
    public async Task WriteXlsxAsync_WritesRunsheetHeadersAndPythonSortOrder()
    {
        var outputDirectory = Path.Combine(Path.GetTempPath(), "up-runsheet-xlsx-" + Guid.NewGuid().ToString("N"));
        var outputPath = Path.Combine(outputDirectory, "runsheet.xlsx");
        Directory.CreateDirectory(outputDirectory);

        try
        {
            var exporter = new RunsheetExporter();
            var response = new TitleResearchExtractionResponse
            {
                Records =
                [
                    new TitleResearchRecord { Reception = "10", Instrument = "A" },
                    new TitleResearchRecord { Reception = "2", Instrument = "B" },
                    new TitleResearchRecord { Reception = "ABC", Instrument = "C" },
                    new TitleResearchRecord { Reception = null, Instrument = "D" }
                ]
            };

            await exporter.WriteXlsxAsync(outputPath, response);

            using var workbook = new XLWorkbook(outputPath);
            var worksheet = workbook.Worksheet("Runsheet");

            var headers = Enumerable.Range(1, 10)
                .Select(column => worksheet.Cell(1, column).GetString())
                .ToArray();

            CollectionAssert.AreEqual(
            new[]
            {
                "Instrument",
                "Book",
                "Page",
                "Reception",
                "Document Date",
                "Filing Date",
                "Grantor",
                "Grantee",
                "Legal Description",
                "Comments"
            }, headers);

            var receptions = Enumerable.Range(2, 4)
                .Select(row => worksheet.Cell(row, 4).GetString())
                .ToArray();
            CollectionAssert.AreEqual(new[] { "2", "10", string.Empty, "ABC" }, receptions);

            var instruments = Enumerable.Range(2, 4)
                .Select(row => worksheet.Cell(row, 1).GetString())
                .ToArray();
            CollectionAssert.AreEqual(new[] { "B", "A", "D", "C" }, instruments);
        }
        finally
        {
            if (Directory.Exists(outputDirectory))
            {
                Directory.Delete(outputDirectory, recursive: true);
            }
        }
    }
}
