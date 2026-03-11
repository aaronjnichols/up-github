using ClosedXML.Excel;
using UnifiedPlatform.TextExtraction.Core.Abstractions;

namespace UnifiedPlatform.TextExtraction.Core.Services;

public sealed class RunsheetExporter : IRunsheetExporter
{
    private static readonly string[] CanonicalFields =
    [
        "instrument",
        "book",
        "page",
        "reception",
        "document_date",
        "filing_date",
        "grantor",
        "grantee",
        "legal_description",
        "comments"
    ];

    private static readonly Dictionary<string, string> HeaderLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["instrument"] = "Instrument",
        ["book"] = "Book",
        ["page"] = "Page",
        ["reception"] = "Reception",
        ["document_date"] = "Document Date",
        ["filing_date"] = "Filing Date",
        ["grantor"] = "Grantor",
        ["grantee"] = "Grantee",
        ["legal_description"] = "Legal Description",
        ["comments"] = "Comments"
    };

    public async Task WriteCsvAsync(string outputPath, TitleResearchExtractionResponse response, CancellationToken cancellationToken = default)
    {
        await RunsheetCsvExporter.WriteAsync(outputPath, response);
        cancellationToken.ThrowIfCancellationRequested();
    }

    public Task WriteXlsxAsync(string outputPath, TitleResearchExtractionResponse response, CancellationToken cancellationToken = default)
    {
        var workbook = CreateWorkbook(response);
        using (workbook)
        {
            var outputDirectory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrWhiteSpace(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }
            workbook.SaveAs(outputPath);
            cancellationToken.ThrowIfCancellationRequested();
        }

        return Task.CompletedTask;
    }

    public Task<byte[]> CreateXlsxAsync(TitleResearchExtractionResponse response, CancellationToken cancellationToken = default)
    {
        using var workbook = CreateWorkbook(response);
        using var memoryStream = new MemoryStream();
        workbook.SaveAs(memoryStream);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(memoryStream.ToArray());
    }

    private static XLWorkbook CreateWorkbook(TitleResearchExtractionResponse response)
    {
        var rows = response.Records
            .OrderBy(record => SortReception(record.Reception).Group)
            .ThenBy(record => SortReception(record.Reception).Value, StringComparer.Ordinal)
            .ToList();

        var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Runsheet");

        for (var col = 0; col < CanonicalFields.Length; col++)
        {
            worksheet.Cell(1, col + 1).Value = HeaderLabels[CanonicalFields[col]];
        }

        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var record = rows[rowIndex];
            var values = new[]
            {
                record.Instrument,
                record.Book,
                record.Page,
                record.Reception,
                record.DocumentDate,
                record.FilingDate,
                record.Grantor,
                record.Grantee,
                record.LegalDescription,
                record.Comments
            };

            for (var col = 0; col < values.Length; col++)
            {
                worksheet.Cell(rowIndex + 2, col + 1).Value = values[col];
            }
        }

        worksheet.Columns().AdjustToContents();

        return workbook;
    }

    private static (int Group, string Value) SortReception(string? reception)
    {
        if (string.IsNullOrWhiteSpace(reception))
        {
            return (1, string.Empty);
        }

        if (long.TryParse(reception, out var number))
        {
            return (0, number.ToString("D12"));
        }

        return (1, reception);
    }
}
