using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text.Json;
using ClosedXML.Excel;
using UnifiedPlatform.LlmEval.Models;

namespace UnifiedPlatform.LlmEval.Services
{
    internal sealed class VisionDatasetCompiler
    {
        private static readonly string[] SupportedImageExtensions = [".png", ".jpg", ".jpeg"];
        private static readonly Regex NumberRegex = new(@"(\d+)(?!.*\d)", RegexOptions.Compiled);
        private const string BoundaryPattern = @"[^A-Za-z0-9]";

        public VisionDatasetManifest Compile(
            VisionBenchmarkDefinition benchmark,
            VisionSpreadsheetMappingDefinition mapping,
            string spreadsheetPath,
            string imageRoot,
            string? manifestImageRoot = null)
        {
            if (!File.Exists(spreadsheetPath))
            {
                throw new FileNotFoundException($"Could not find spreadsheet: {spreadsheetPath}");
            }

            if (!Directory.Exists(imageRoot))
            {
                throw new DirectoryNotFoundException($"Could not find image root: {imageRoot}");
            }

            using var workbook = new XLWorkbook(spreadsheetPath);
            var worksheet = string.IsNullOrWhiteSpace(mapping.Worksheet)
                ? workbook.Worksheets.First()
                : workbook.Worksheet(mapping.Worksheet);
            var usedRange = worksheet.RangeUsed()
                ?? throw new InvalidOperationException($"Spreadsheet '{spreadsheetPath}' does not contain any used cells.");
            var rows = usedRange.RowsUsed().ToList();
            if (mapping.HasHeaderRow && rows.Count < 2)
            {
                throw new InvalidOperationException($"Spreadsheet '{spreadsheetPath}' must include a header row and at least one data row.");
            }
            if (!mapping.HasHeaderRow && rows.Count < 1)
            {
                throw new InvalidOperationException($"Spreadsheet '{spreadsheetPath}' must include at least one data row.");
            }

            var headers = mapping.HasHeaderRow
                ? BuildHeaders(rows[0])
                : new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var documentIdColumnNumber = ResolveColumnNumber(headers, mapping.DocumentIdColumn, mapping.DocumentIdColumnNumber, "document id");
            var fieldColumnNumbers = mapping.Fields.ToDictionary(
                pair => pair.Key,
                pair => ResolveColumnNumber(headers, pair.Value.Column, pair.Value.ColumnNumber, $"field '{pair.Key}'"),
                StringComparer.OrdinalIgnoreCase);
            var dataRows = mapping.HasHeaderRow ? rows.Skip(1) : rows;

            int imageKeyColumnNumber = 0;
            var explicitImageColumnNumbers = new List<int>();

            if (mapping.ImageColumns.Count == 0 && mapping.ImageColumnNumbers.Count == 0)
            {
                imageKeyColumnNumber = ResolveColumnNumber(
                    headers,
                    string.IsNullOrWhiteSpace(mapping.ImageKeyColumn) ? mapping.DocumentIdColumn : mapping.ImageKeyColumn,
                    mapping.ImageKeyColumnNumber ?? (string.IsNullOrWhiteSpace(mapping.ImageKeyColumn) ? mapping.DocumentIdColumnNumber : null),
                    "image key");
            }
            else
            {
                foreach (var imageColumn in mapping.ImageColumns)
                {
                    explicitImageColumnNumbers.Add(ResolveColumnNumber(headers, imageColumn, null, $"image column '{imageColumn}'"));
                }

                foreach (var imageColumnNumber in mapping.ImageColumnNumbers)
                {
                    if (imageColumnNumber <= 0)
                    {
                        throw new InvalidOperationException($"Image column numbers must be positive. Found '{imageColumnNumber}'.");
                    }

                    explicitImageColumnNumbers.Add(imageColumnNumber);
                }
            }

            var records = new List<CompilerRow>();
            foreach (var row in dataRows)
            {
                var documentId = ReadCell(row, documentIdColumnNumber);
                if (string.IsNullOrWhiteSpace(documentId))
                {
                    continue;
                }

                if (mapping.IgnoredDocumentIds.Contains(documentId.Trim(), StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                records.Add(new CompilerRow
                {
                    DocumentId = documentId.Trim(),
                    ImageKey = (mapping.ImageColumns.Count == 0 && mapping.ImageColumnNumbers.Count == 0
                        ? ReadCell(row, imageKeyColumnNumber)
                        : documentId).Trim(),
                    ExplicitImages = ReadExplicitImages(row, explicitImageColumnNumbers)
                        .Select(NormalizeImageReference)
                        .Where(value => !string.IsNullOrWhiteSpace(value))
                        .Cast<string>()
                        .ToList(),
                    Values = fieldColumnNumbers.ToDictionary(
                        pair => pair.Key,
                        pair => ReadCell(row, pair.Value),
                        StringComparer.OrdinalIgnoreCase)
                });
            }

            var manifest = new VisionDatasetManifest
            {
                BenchmarkId = benchmark.BenchmarkId,
                DefaultImageRoot = string.IsNullOrWhiteSpace(manifestImageRoot) ? imageRoot : manifestImageRoot
            };

            var allImages = Directory.EnumerateFiles(imageRoot, "*.*", SearchOption.AllDirectories)
                .Where(path => SupportedImageExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
                .ToList();

            foreach (var group in records.GroupBy(record => record.DocumentId, StringComparer.OrdinalIgnoreCase).OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase))
            {
                var explicitImages = group
                    .SelectMany(record => record.ExplicitImages)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                var imageKey = group.Select(record => record.ImageKey).FirstOrDefault(key => !string.IsNullOrWhiteSpace(key)) ?? group.Key;
                var images = explicitImages.Count > 0
                    ? explicitImages
                    : ResolveImages(allImages, imageRoot, imageKey, mapping.ImageMatchMode);
                if (images.Count == 0)
                {
                    throw new InvalidOperationException($"No images matched document '{group.Key}' using image key '{imageKey}'.");
                }

                var truth = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
                foreach (var field in benchmark.Fields)
                {
                    if (!mapping.Fields.TryGetValue(field.Name, out var fieldMapping))
                    {
                        throw new InvalidOperationException($"Mapping file does not define a column for benchmark field '{field.Name}'.");
                    }

                    var values = group
                        .Select(record => record.Values.TryGetValue(field.Name, out var value) ? value : string.Empty)
                        .Where(value => !string.IsNullOrWhiteSpace(value))
                        .ToList();

                    truth[field.Name] = BuildTruthValue(field, fieldMapping, values);
                }

                manifest.Cases.Add(new VisionCaseDefinition
                {
                    CaseId = group.Key,
                    Images = images,
                    Truth = truth
                });
            }

            return manifest;
        }

        private static int ResolveColumnNumber(
            IReadOnlyDictionary<string, int> headers,
            string columnName,
            int? columnNumber,
            string label)
        {
            if (columnNumber.HasValue)
            {
                if (columnNumber.Value <= 0)
                {
                    throw new InvalidOperationException($"Spreadsheet column number for {label} must be positive. Found '{columnNumber.Value}'.");
                }

                return columnNumber.Value;
            }

            if (!string.IsNullOrWhiteSpace(columnName) && headers.TryGetValue(columnName, out var resolved))
            {
                return resolved;
            }

            if (!string.IsNullOrWhiteSpace(columnName))
            {
                throw new InvalidOperationException($"Spreadsheet is missing header '{columnName}'.");
            }

            throw new InvalidOperationException($"Spreadsheet mapping is missing a column definition for {label}.");
        }

        private static Dictionary<string, int> BuildHeaders(IXLRangeRow headerRow)
        {
            var headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var cell in headerRow.Cells())
            {
                var header = cell.GetString().Trim();
                if (string.IsNullOrWhiteSpace(header) || headers.ContainsKey(header))
                {
                    continue;
                }

                headers[header] = cell.Address.ColumnNumber;
            }

            return headers;
        }

        private static string ReadCell(IXLRangeRow row, int columnNumber)
            => row.Cell(columnNumber).GetString();

        private static IEnumerable<string> ReadExplicitImages(
            IXLRangeRow row,
            IReadOnlyList<int> imageColumnNumbers)
        {
            foreach (var imageColumnNumber in imageColumnNumbers)
            {
                var value = row.Cell(imageColumnNumber).GetString();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    yield return value;
                }
            }
        }

        private static List<string> ResolveImages(IReadOnlyList<string> allImages, string imageRoot, string imageKey, string matchMode)
        {
            var normalizedKey = imageKey.Trim();
            var matches = allImages
                .Where(path =>
                {
                    var fileName = Path.GetFileNameWithoutExtension(path);
                    return MatchesImageKey(fileName, normalizedKey, matchMode);
                })
                .OrderBy(path => GetSortNumber(path))
                .ThenBy(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)
                .Select(path => Path.GetRelativePath(imageRoot, path))
                .ToList();

            return matches;
        }

        private JsonElement BuildTruthValue(VisionFieldDefinition field, VisionSpreadsheetFieldMapping mapping, IReadOnlyList<string> values)
        {
            if (field.OutputType.Equals("string[]", StringComparison.OrdinalIgnoreCase))
            {
                var delimiter = string.IsNullOrWhiteSpace(mapping.Delimiter) ? ";" : mapping.Delimiter;
                var entries = values
                    .SelectMany(value => value.Split([delimiter], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                return VisionScoringService.CreateJsonElement(entries);
            }

            var first = values.FirstOrDefault();
            if (string.IsNullOrWhiteSpace(first))
            {
                return VisionScoringService.CreateJsonElement(null);
            }

            if (field.OutputType.Equals("date", StringComparison.OrdinalIgnoreCase))
            {
                return VisionScoringService.CreateJsonElement(NormalizeDateValue(first));
            }

            return VisionScoringService.CreateJsonElement(first.Trim());
        }

        private static string? NormalizeImageReference(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var trimmed = value.Trim();
            if (Uri.TryCreate(trimmed, UriKind.Absolute, out var absoluteUri) && absoluteUri.IsFile)
            {
                return Path.GetFileName(absoluteUri.LocalPath);
            }

            if (Uri.TryCreate(trimmed, UriKind.Absolute, out absoluteUri))
            {
                return Path.GetFileName(absoluteUri.AbsolutePath);
            }

            return trimmed.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
        }

        private static bool MatchesImageKey(string fileName, string imageKey, string matchMode)
        {
            if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(imageKey))
            {
                return false;
            }

            var escapedKey = Regex.Escape(imageKey);
            var pattern = string.Equals(matchMode, "contains", StringComparison.OrdinalIgnoreCase)
                ? $@"(^|{BoundaryPattern}){escapedKey}($|{BoundaryPattern})"
                : $@"^{escapedKey}($|{BoundaryPattern})";

            return Regex.IsMatch(fileName, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        private static int GetSortNumber(string path)
        {
            var match = NumberRegex.Match(Path.GetFileNameWithoutExtension(path));
            return match.Success && int.TryParse(match.Value, out var value) ? value : int.MaxValue;
        }

        private sealed class CompilerRow
        {
            public string DocumentId { get; set; } = string.Empty;
            public string ImageKey { get; set; } = string.Empty;
            public List<string> ExplicitImages { get; set; } = new();
            public Dictionary<string, string> Values { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        }

        private static string NormalizeDateValue(string value)
        {
            var trimmed = value.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                return trimmed;
            }

            return DateTime.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var parsed)
                || DateTime.TryParse(trimmed, CultureInfo.GetCultureInfo("en-US"), DateTimeStyles.AllowWhiteSpaces, out parsed)
                ? parsed.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : trimmed;
        }
    }
}
