using System.Text;

internal static class RunsheetCsvExporter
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

    public static Task WriteAsync(string outputPath, TitleResearchExtractionResponse response)
    {
        var rows = response.Records
            .OrderBy(record => SortReception(record.Reception))
            .ToList();

        var builder = new StringBuilder();
        builder.AppendLine(string.Join(",", CanonicalFields.Select(ToCsv)));

        foreach (var record in rows)
        {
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

            builder.AppendLine(string.Join(",", values.Select(ToCsv)));
        }

        return File.WriteAllTextAsync(outputPath, builder.ToString(), Encoding.UTF8);
    }

    private static string SortReception(string? reception)
    {
        if (string.IsNullOrWhiteSpace(reception))
        {
            return "999999999999";
        }

        if (long.TryParse(reception, out var number))
        {
            return number.ToString("D12");
        }

        return reception;
    }

    private static string ToCsv(string? value)
    {
        var sanitized = value?.Replace("\"", "\"\"") ?? string.Empty;
        return $"\"{sanitized}\"";
    }
}
