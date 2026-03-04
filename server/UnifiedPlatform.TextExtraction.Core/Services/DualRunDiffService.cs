using System.Text.Json;
using System.Text.Json.Nodes;
using ClosedXML.Excel;
using UnifiedPlatform.TextExtraction.Core.Models;

namespace UnifiedPlatform.TextExtraction.Core.Services;

public static class DualRunDiffService
{
    public static async Task<DualRunDiffSummary> CompareAsync(
        string legacyOutputDirectory,
        string nativeOutputDirectory,
        string outputDirectory,
        CancellationToken cancellationToken = default)
    {
        var diffs = new List<DualRunArtifactDiff>();

        CompareArtifact(diffs, legacyOutputDirectory, nativeOutputDirectory, "parsed_output.json", "json", CompareJson);
        CompareArtifact(diffs, legacyOutputDirectory, nativeOutputDirectory, "runsheet.csv", "text", CompareText);
        CompareArtifact(diffs, legacyOutputDirectory, nativeOutputDirectory, "runsheet.xlsx", "xlsx_semantic", CompareXlsx);

        CompareArtifactSets(diffs, legacyOutputDirectory, nativeOutputDirectory, "sample_*_parsed_output.json", "json", CompareJson);
        CompareArtifactSets(diffs, legacyOutputDirectory, nativeOutputDirectory, "sample_*_raw_response.txt", "text", CompareText);
        CompareArtifactSets(diffs, legacyOutputDirectory, nativeOutputDirectory, "sample_*_errors.json", "json", CompareJson);
        CompareArtifactSets(diffs, legacyOutputDirectory, nativeOutputDirectory, "sample_*_request_diagnostics.json", "json", CompareJson);
        CompareArtifactSets(diffs, legacyOutputDirectory, nativeOutputDirectory, "sample_*_image_manifest.json", "json", CompareJson);

        var overlaysDiff = CompareOverlaySemantics(legacyOutputDirectory, nativeOutputDirectory);
        diffs.Add(overlaysDiff);

        var unexpectedDiffs = diffs.Where(diff => !string.Equals(diff.Status, "match", StringComparison.OrdinalIgnoreCase)).ToList();

        var summary = new DualRunDiffSummary
        {
            LegacyOutputDirectory = legacyOutputDirectory,
            NativeOutputDirectory = nativeOutputDirectory,
            OutputDirectory = outputDirectory,
            Pass = unexpectedDiffs.Count == 0,
            ArtifactDiffs = diffs,
            UnexpectedDiffs = unexpectedDiffs
        };

        var summaryPath = Path.Combine(outputDirectory, "dual_run_diff_summary.json");
        var json = JsonSerializer.Serialize(summary, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        await File.WriteAllTextAsync(summaryPath, json, cancellationToken);
        return summary;
    }

    private static void CompareArtifact(
        List<DualRunArtifactDiff> diffs,
        string legacyDir,
        string nativeDir,
        string relativePath,
        string comparison,
        Func<string, string, (bool IsMatch, string? Details)> comparer)
    {
        var legacyPath = Path.Combine(legacyDir, relativePath);
        var nativePath = Path.Combine(nativeDir, relativePath);

        if (!File.Exists(legacyPath) || !File.Exists(nativePath))
        {
            diffs.Add(new DualRunArtifactDiff
            {
                Artifact = relativePath,
                Comparison = comparison,
                Status = "missing",
                Details = $"legacy_exists={File.Exists(legacyPath)}, native_exists={File.Exists(nativePath)}"
            });
            return;
        }

        var (isMatch, details) = comparer(legacyPath, nativePath);
        diffs.Add(new DualRunArtifactDiff
        {
            Artifact = relativePath,
            Comparison = comparison,
            Status = isMatch ? "match" : "diff",
            Details = details
        });
    }

    private static void CompareArtifactSets(
        List<DualRunArtifactDiff> diffs,
        string legacyDir,
        string nativeDir,
        string pattern,
        string comparison,
        Func<string, string, (bool IsMatch, string? Details)> comparer)
    {
        var legacyFiles = Directory
            .EnumerateFiles(legacyDir, pattern, SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var nativeFiles = Directory
            .EnumerateFiles(nativeDir, pattern, SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (!legacyFiles.SequenceEqual(nativeFiles, StringComparer.OrdinalIgnoreCase))
        {
            diffs.Add(new DualRunArtifactDiff
            {
                Artifact = pattern,
                Comparison = "set",
                Status = "diff",
                Details = $"legacy=[{string.Join(",", legacyFiles)}], native=[{string.Join(",", nativeFiles)}]"
            });
            return;
        }

        foreach (var fileName in legacyFiles)
        {
            var legacyPath = Path.Combine(legacyDir, fileName!);
            var nativePath = Path.Combine(nativeDir, fileName!);
            var (isMatch, details) = comparer(legacyPath, nativePath);
            diffs.Add(new DualRunArtifactDiff
            {
                Artifact = fileName!,
                Comparison = comparison,
                Status = isMatch ? "match" : "diff",
                Details = details
            });
        }
    }

    private static DualRunArtifactDiff CompareOverlaySemantics(string legacyDir, string nativeDir)
    {
        var legacyOverlayDir = Path.Combine(legacyDir, "bbox_overlays");
        var nativeOverlayDir = Path.Combine(nativeDir, "bbox_overlays");

        if (!Directory.Exists(legacyOverlayDir) && !Directory.Exists(nativeOverlayDir))
        {
            return new DualRunArtifactDiff
            {
                Artifact = "bbox_overlays",
                Comparison = "overlay_semantic",
                Status = "match",
                Details = "Neither run produced overlays."
            };
        }

        if (!Directory.Exists(legacyOverlayDir) || !Directory.Exists(nativeOverlayDir))
        {
            return new DualRunArtifactDiff
            {
                Artifact = "bbox_overlays",
                Comparison = "overlay_semantic",
                Status = "diff",
                Details = $"legacy_exists={Directory.Exists(legacyOverlayDir)}, native_exists={Directory.Exists(nativeOverlayDir)}"
            };
        }

        var legacyFiles = Directory
            .EnumerateFiles(legacyOverlayDir, "*.png", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(legacyOverlayDir, path))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var nativeFiles = Directory
            .EnumerateFiles(nativeOverlayDir, "*.png", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(nativeOverlayDir, path))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (!legacyFiles.SequenceEqual(nativeFiles, StringComparer.OrdinalIgnoreCase))
        {
            return new DualRunArtifactDiff
            {
                Artifact = "bbox_overlays",
                Comparison = "overlay_semantic",
                Status = "diff",
                Details = $"legacy=[{string.Join(",", legacyFiles)}], native=[{string.Join(",", nativeFiles)}]"
            };
        }

        // Semantic comparison for overlays is derived from parsed output + image manifests.
        var manifestCompare = CompareManifestSets(legacyDir, nativeDir);
        return new DualRunArtifactDiff
        {
            Artifact = "bbox_overlays",
            Comparison = "overlay_semantic",
            Status = manifestCompare.IsMatch ? "match" : "diff",
            Details = manifestCompare.Details
        };
    }

    private static (bool IsMatch, string? Details) CompareManifestSets(string legacyDir, string nativeDir)
    {
        var legacyManifests = Directory
            .EnumerateFiles(legacyDir, "*image_manifest.json", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var nativeManifests = Directory
            .EnumerateFiles(nativeDir, "*image_manifest.json", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (!legacyManifests.SequenceEqual(nativeManifests, StringComparer.OrdinalIgnoreCase))
        {
            return (false, $"manifest_set legacy=[{string.Join(",", legacyManifests)}], native=[{string.Join(",", nativeManifests)}]");
        }

        foreach (var fileName in legacyManifests)
        {
            var legacyPath = Path.Combine(legacyDir, fileName!);
            var nativePath = Path.Combine(nativeDir, fileName!);
            var compared = CompareJson(legacyPath, nativePath);
            if (!compared.IsMatch)
            {
                return (false, $"manifest_diff {fileName}: {compared.Details}");
            }
        }

        return (true, "Compared overlay file set and manifests for geometry+label semantics.");
    }

    private static (bool IsMatch, string? Details) CompareText(string leftPath, string rightPath)
    {
        var left = File.ReadAllText(leftPath);
        var right = File.ReadAllText(rightPath);
        return left == right ? (true, null) : (false, "Text content differs.");
    }

    private static (bool IsMatch, string? Details) CompareJson(string leftPath, string rightPath)
    {
        try
        {
            var leftNode = JsonNode.Parse(File.ReadAllText(leftPath));
            var rightNode = JsonNode.Parse(File.ReadAllText(rightPath));
            var isEqual = JsonNode.DeepEquals(leftNode, rightNode);
            return isEqual ? (true, null) : (false, "JSON semantic content differs.");
        }
        catch (Exception ex)
        {
            return (false, $"JSON compare failed: {ex.Message}");
        }
    }

    private static (bool IsMatch, string? Details) CompareXlsx(string leftPath, string rightPath)
    {
        try
        {
            using var leftBook = new XLWorkbook(leftPath);
            using var rightBook = new XLWorkbook(rightPath);

            var leftSheet = leftBook.Worksheets.FirstOrDefault();
            var rightSheet = rightBook.Worksheets.FirstOrDefault();
            if (leftSheet is null || rightSheet is null)
            {
                return (false, "Missing worksheet.");
            }

            var leftValues = SerializeSheet(leftSheet);
            var rightValues = SerializeSheet(rightSheet);
            return leftValues == rightValues ? (true, null) : (false, "Worksheet cell values differ.");
        }
        catch (Exception ex)
        {
            return (false, $"XLSX compare failed: {ex.Message}");
        }
    }

    private static string SerializeSheet(IXLWorksheet sheet)
    {
        var range = sheet.RangeUsed();
        if (range is null)
        {
            return string.Empty;
        }

        var rows = new List<string>();
        foreach (var row in range.Rows())
        {
            var cells = row.CellsUsed(XLCellsUsedOptions.AllContents)
                .OrderBy(cell => cell.Address.ColumnNumber)
                .Select(cell => $"{cell.Address.ColumnNumber}:{cell.GetFormattedString()}");
            rows.Add($"{row.RowNumber()}|{string.Join("|", cells)}");
        }

        return string.Join("\n", rows);
    }
}
