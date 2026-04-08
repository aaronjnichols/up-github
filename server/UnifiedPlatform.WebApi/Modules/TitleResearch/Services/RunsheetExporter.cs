using System.Globalization;
using ClosedXML.Excel;
using UnifiedPlatform.WebApi.Modules.TitleResearch.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TitleResearch.Services;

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
            worksheet.Cell(rowIndex + 2, 1).Value = record.Instrument;
            worksheet.Cell(rowIndex + 2, 2).Value = record.Book;
            worksheet.Cell(rowIndex + 2, 3).Value = record.Page;
            worksheet.Cell(rowIndex + 2, 4).Value = record.Reception;
            WriteDateCell(worksheet.Cell(rowIndex + 2, 5), record.DocumentDate);
            WriteDateCell(worksheet.Cell(rowIndex + 2, 6), record.FilingDate);
            worksheet.Cell(rowIndex + 2, 7).Value = record.Grantor;
            worksheet.Cell(rowIndex + 2, 8).Value = record.Grantee;
            worksheet.Cell(rowIndex + 2, 9).Value = record.LegalDescription;
            worksheet.Cell(rowIndex + 2, 10).Value = record.Comments;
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

    private static void WriteDateCell(IXLCell cell, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            cell.Value = value;
            return;
        }

        if (TryParseDate(value, out var date))
        {
            cell.Value = date.ToDateTime(TimeOnly.MinValue);
            cell.Style.DateFormat.Format = "m/d/yyyy";
            return;
        }

        cell.Value = value;
    }

    private static bool TryParseDate(string value, out DateOnly date)
    {
        return DateOnly.TryParseExact(
            value.Trim(),
            ["yyyy-MM-dd", "M/d/yyyy", "M/dd/yyyy", "MM/d/yyyy", "MM/dd/yyyy"],
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out date);
    }
}
