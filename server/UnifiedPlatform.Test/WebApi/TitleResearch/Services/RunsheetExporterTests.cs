using ClosedXML.Excel;
using UnifiedPlatform.WebApi.Modules.TitleResearch.Services;
using UnifiedPlatform.WebApi.Modules.TitleResearch.ViewModels;

namespace UnifiedPlatform.Test.WebApi.TitleResearch.Services;

[TestClass]
public class RunsheetExporterTests
{
    [TestMethod]
    public async Task CreateXlsxAsync_WhenRecordContainsDates_WritesExcelDateCells()
    {
        var exporter = new RunsheetExporter();

        var bytes = await exporter.CreateXlsxAsync(new TitleResearchExtractionResponse
        {
            Records =
            [
                new TitleResearchRecord
                {
                    DocumentDate = "2026-03-18",
                    FilingDate = "03/20/2026"
                }
            ]
        });

        using var stream = new MemoryStream(bytes, writable: false);
        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheet("Runsheet");

        Assert.AreEqual(XLDataType.DateTime, worksheet.Cell(2, 5).DataType);
        Assert.AreEqual(XLDataType.DateTime, worksheet.Cell(2, 6).DataType);
        Assert.AreEqual(new DateTime(2026, 3, 18), worksheet.Cell(2, 5).GetDateTime());
        Assert.AreEqual(new DateTime(2026, 3, 20), worksheet.Cell(2, 6).GetDateTime());
        Assert.AreEqual("m/d/yyyy", worksheet.Cell(2, 5).Style.DateFormat.Format);
        Assert.AreEqual("m/d/yyyy", worksheet.Cell(2, 6).Style.DateFormat.Format);
        Assert.AreEqual("3/18/2026", worksheet.Cell(2, 5).GetFormattedString());
        Assert.AreEqual("3/20/2026", worksheet.Cell(2, 6).GetFormattedString());
    }
}
