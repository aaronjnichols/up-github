using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.StaticFiles;
using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence.Services;

public interface IDueDiligenceViewerArtifactsService
{
    Task<DueDiligenceViewerPackage> GetViewerPackageAsync(DueDiligenceReportRequest reportRequest, CancellationToken cancellationToken = default);
    Task<DueDiligenceViewerFileResult?> GetFileAsync(DueDiligenceReportRequest reportRequest, string relativePath, CancellationToken cancellationToken = default);
}

public sealed class DueDiligenceViewerPackage
{
    public JsonElement? AnalysisResults { get; init; }
    public IReadOnlyList<DueDiligenceMapLayerViewModel> Layers { get; init; } = [];
    public IReadOnlyList<DueDiligenceViewerArtifactDownloadViewModel> Artifacts { get; init; } = [];
    public IReadOnlyList<string> Warnings { get; init; } = [];
    public bool ChatEnabled { get; init; }
}

public sealed class DueDiligenceViewerFileResult : IDisposable
{
    public required Stream Content { get; init; }
    public required string FileName { get; init; }
    public required string ContentType { get; init; }

    public void Dispose()
    {
        Content.Dispose();
    }
}

public class DueDiligenceViewerArtifactsService(
    BlobServiceClient blobServiceClient,
    ILogger<DueDiligenceViewerArtifactsService> logger) : IDueDiligenceViewerArtifactsService
{
    private const string DueDiligenceContainerName = "duediligence";
    private const string ViewerManifestFileName = "viewer_manifest.json";
    private const string AnalysisResultsFileName = "analysis_results.json";
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private static readonly FileExtensionContentTypeProvider ContentTypeProvider = CreateContentTypeProvider();
    private static readonly SemaphoreSlim ExtractionSemaphore = new(1, 1);

    public async Task<DueDiligenceViewerPackage> GetViewerPackageAsync(
        DueDiligenceReportRequest reportRequest,
        CancellationToken cancellationToken = default)
    {
        var loadedPackage = await LoadPackageAsync(reportRequest, cancellationToken);

        if (loadedPackage is null)
        {
            var warnings = new List<string>();
            if (string.Equals(reportRequest.Status, "COMPLETE", StringComparison.OrdinalIgnoreCase))
            {
                warnings.Add("This request is marked complete, but the analysis package is not available yet.");
            }

            return new DueDiligenceViewerPackage
            {
                Warnings = warnings
            };
        }

        return new DueDiligenceViewerPackage
        {
            AnalysisResults = loadedPackage.AnalysisResults,
            Layers = loadedPackage.Layers,
            Artifacts = loadedPackage.Artifacts,
            Warnings = loadedPackage.Warnings,
            ChatEnabled = loadedPackage.AnalysisResults is not null
        };
    }

    public async Task<DueDiligenceViewerFileResult?> GetFileAsync(
        DueDiligenceReportRequest reportRequest,
        string relativePath,
        CancellationToken cancellationToken = default)
    {
        var normalizedRelativePath = NormalizeRelativePath(relativePath);
        if (normalizedRelativePath is null)
        {
            return null;
        }

        var loadedPackage = await LoadPackageAsync(reportRequest, cancellationToken);
        if (loadedPackage is null || !loadedPackage.AllowedRelativePaths.Contains(normalizedRelativePath))
        {
            return null;
        }

        var fullPath = Path.Combine(loadedPackage.ExtractDirectory, normalizedRelativePath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(fullPath))
        {
            return null;
        }

        return new DueDiligenceViewerFileResult
        {
            Content = File.OpenRead(fullPath),
            FileName = Path.GetFileName(fullPath),
            ContentType = ResolveContentType(fullPath)
        };
    }

    private async Task<LoadedViewerPackage?> LoadPackageAsync(
        DueDiligenceReportRequest reportRequest,
        CancellationToken cancellationToken)
    {
        var latestOutput = reportRequest.DueDiligenceReportRequestOutputs
            .Where(output => !output.IsDeleted)
            .OrderByDescending(output => output.CreatedUtc)
            .ThenByDescending(output => output.Id)
            .FirstOrDefault();

        if (latestOutput is null)
        {
            return null;
        }

        var extractDirectory = await EnsureExtractedAsync(reportRequest.Id, latestOutput, cancellationToken);
        var cacheToken = $"{latestOutput.Id}_{latestOutput.ModifiedUtc}";
        var warnings = new List<string>();
        var analysisResults = TryReadJsonFile(Path.Combine(extractDirectory, AnalysisResultsFileName));

        var manifestPath = Path.Combine(extractDirectory, ViewerManifestFileName);
        var manifest = await ReadManifestAsync(manifestPath, cancellationToken);

        if (manifest is null)
        {
            warnings.Add("Viewer manifest is not available for this request yet.");
        }

        var layers = BuildLayers(reportRequest.Id, extractDirectory, manifest, cacheToken, warnings);
        var artifacts = BuildArtifacts(reportRequest, manifest, latestOutput, extractDirectory, cacheToken, warnings);
        var allowedPaths = BuildAllowedRelativePaths(manifest, extractDirectory);

        if (analysisResults is not null)
        {
            allowedPaths.Add(AnalysisResultsFileName);

            if (artifacts.All(artifact => !artifact.DownloadUrl.EndsWith($"/{AnalysisResultsFileName}", StringComparison.OrdinalIgnoreCase)))
            {
                artifacts.Insert(0, new DueDiligenceViewerArtifactDownloadViewModel
                {
                    Id = "analysis-results",
                    Name = "Analysis Results JSON",
                    Kind = "analysis",
                    ContentType = "application/json",
                    DownloadUrl = BuildViewerFileUrl(reportRequest.Id, AnalysisResultsFileName, cacheToken)
                });
            }
        }

        if (File.Exists(manifestPath))
        {
            allowedPaths.Add(ViewerManifestFileName);
        }

        return new LoadedViewerPackage
        {
            ExtractDirectory = extractDirectory,
            AnalysisResults = analysisResults,
            Layers = layers,
            Artifacts = artifacts,
            Warnings = warnings,
            AllowedRelativePaths = allowedPaths
        };
    }

    private async Task<string> EnsureExtractedAsync(
        int reportRequestId,
        DueDiligenceReportRequestOutput latestOutput,
        CancellationToken cancellationToken)
    {
        var requestCacheDirectory = Path.Combine(
            Path.GetTempPath(),
            "UnifiedPlatform",
            "due-diligence-viewer",
            reportRequestId.ToString());
        var versionDirectoryName = $"{latestOutput.Id}_{latestOutput.ModifiedUtc}";
        var extractDirectory = Path.Combine(requestCacheDirectory, versionDirectoryName);
        var manifestPath = Path.Combine(extractDirectory, ViewerManifestFileName);
        var analysisResultsPath = Path.Combine(extractDirectory, AnalysisResultsFileName);

        if (Directory.Exists(extractDirectory) && (File.Exists(manifestPath) || File.Exists(analysisResultsPath)))
        {
            return extractDirectory;
        }

        await ExtractionSemaphore.WaitAsync(cancellationToken);

        try
        {
            if (Directory.Exists(extractDirectory) && (File.Exists(manifestPath) || File.Exists(analysisResultsPath)))
            {
                return extractDirectory;
            }

            Directory.CreateDirectory(requestCacheDirectory);

            foreach (var directory in Directory.GetDirectories(requestCacheDirectory))
            {
                if (!directory.Equals(extractDirectory, StringComparison.OrdinalIgnoreCase))
                {
                    TryDeleteDirectory(directory);
                }
            }

            TryDeleteDirectory(extractDirectory);
            Directory.CreateDirectory(extractDirectory);

            var blobClient = blobServiceClient
                .GetBlobContainerClient(DueDiligenceContainerName)
                .GetBlobClient(GetBlobName(latestOutput));

            var archivePath = Path.Combine(requestCacheDirectory, $"{versionDirectoryName}.zip");
            if (File.Exists(archivePath))
            {
                File.Delete(archivePath);
            }

            await blobClient.DownloadToAsync(archivePath, cancellationToken);
            ZipFile.ExtractToDirectory(archivePath, extractDirectory, overwriteFiles: true);
            File.Delete(archivePath);
        }
        finally
        {
            ExtractionSemaphore.Release();
        }

        return extractDirectory;
    }

    private static string GetBlobName(DueDiligenceReportRequestOutput output)
    {
        if (!string.IsNullOrWhiteSpace(output.FileName))
        {
            return output.FileName;
        }

        return Uri.TryCreate(output.FileUrl, UriKind.Absolute, out var uri)
            ? uri.Segments.Last().TrimEnd('/')
            : output.FileUrl.TrimStart('/');
    }

    private static JsonElement? TryReadJsonFile(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        using var document = JsonDocument.Parse(File.ReadAllText(path));
        return document.RootElement.Clone();
    }

    private static async Task<ViewerManifest?> ReadManifestAsync(string manifestPath, CancellationToken cancellationToken)
    {
        if (!File.Exists(manifestPath))
        {
            return null;
        }

        await using var stream = File.OpenRead(manifestPath);
        return await JsonSerializer.DeserializeAsync<ViewerManifest>(stream, JsonOptions, cancellationToken);
    }

    private static List<DueDiligenceMapLayerViewModel> BuildLayers(
        int reportRequestId,
        string extractDirectory,
        ViewerManifest? manifest,
        string cacheToken,
        List<string> warnings)
    {
        if (manifest?.Layers is null || manifest.Layers.Count == 0)
        {
            return [];
        }

        var layers = new List<DueDiligenceMapLayerViewModel>(manifest.Layers.Count);

        foreach (var layer in manifest.Layers)
        {
            var layerName = !string.IsNullOrWhiteSpace(layer.Name) ? layer.Name : layer.Label;
            var layerRelativePath = ResolveLayerRelativePath(extractDirectory, layer);

            if (string.IsNullOrWhiteSpace(layer.Id)
                || string.IsNullOrWhiteSpace(layerName)
                || string.IsNullOrWhiteSpace(layerRelativePath))
            {
                warnings.Add("A viewer layer was skipped because it was missing required metadata.");
                continue;
            }

            layers.Add(new DueDiligenceMapLayerViewModel
            {
                Id = layer.Id,
                Name = layerName,
                Group = string.IsNullOrWhiteSpace(layer.Group) ? ResolveLayerGroup(layer) : layer.Group,
                GeometryType = ResolveGeometryType(layer),
                SourceUrl = BuildViewerFileUrl(reportRequestId, layerRelativePath, cacheToken),
                VisibleByDefault = layer.VisibleByDefault || string.Equals(layer.SourceType, "aoi", StringComparison.OrdinalIgnoreCase),
                ZIndex = layer.ZIndex != 0 ? layer.ZIndex : ResolveZIndex(layer),
                LegendItems = layer.LegendItems?.Select(ToLegendItem).ToArray() ?? [],
                Renderer = layer.Renderer is not null
                    ? ToRenderer(layer.Renderer)
                    : layer.Symbology is null ? null : BuildRenderer(layer.Symbology, layer)
            });
        }

        return layers;
    }

    private static List<DueDiligenceViewerArtifactDownloadViewModel> BuildArtifacts(
        DueDiligenceReportRequest reportRequest,
        ViewerManifest? manifest,
        DueDiligenceReportRequestOutput latestOutput,
        string extractDirectory,
        string cacheToken,
        List<string> warnings)
    {
        var artifacts = new List<DueDiligenceViewerArtifactDownloadViewModel>();

        if (manifest?.Artifacts is not null)
        {
            foreach (var artifact in manifest.Artifacts)
            {
                if (string.IsNullOrWhiteSpace(artifact.Id)
                    || string.IsNullOrWhiteSpace(artifact.Name)
                    || string.IsNullOrWhiteSpace(artifact.RelativePath))
                {
                    warnings.Add("A viewer artifact was skipped because it was missing required metadata.");
                    continue;
                }

                var normalizedPath = NormalizeRelativePath(artifact.RelativePath);
                if (normalizedPath is null)
                {
                    warnings.Add($"Viewer artifact '{artifact.Name}' has an invalid relative path.");
                    continue;
                }

                var fullPath = Path.Combine(extractDirectory, normalizedPath.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(fullPath))
                {
                    warnings.Add($"Viewer artifact '{artifact.Name}' is listed in the manifest but the file is missing.");
                    continue;
                }

                artifacts.Add(new DueDiligenceViewerArtifactDownloadViewModel
                {
                    Id = artifact.Id,
                    Name = artifact.Name,
                    Kind = string.IsNullOrWhiteSpace(artifact.Kind) ? "artifact" : artifact.Kind,
                    ContentType = string.IsNullOrWhiteSpace(artifact.ContentType) ? ResolveContentType(fullPath) : artifact.ContentType,
                    DownloadUrl = BuildViewerFileUrl(reportRequest.Id, normalizedPath, cacheToken)
                });
            }
        }

        foreach (var relativePath in GetFallbackArtifactPaths(extractDirectory))
        {
            artifacts.Add(new DueDiligenceViewerArtifactDownloadViewModel
            {
                Id = $"artifact-{relativePath.Replace('/', '-')}",
                Name = Path.GetFileName(relativePath),
                Kind = "artifact",
                ContentType = ResolveContentType(relativePath),
                DownloadUrl = BuildViewerFileUrl(reportRequest.Id, relativePath, cacheToken)
            });
        }

        if (!string.IsNullOrWhiteSpace(latestOutput.FileUrl))
        {
            artifacts.Add(new DueDiligenceViewerArtifactDownloadViewModel
            {
                Id = $"output-zip-{latestOutput.Id}",
                Name = latestOutput.FileName,
                Kind = "archive",
                ContentType = latestOutput.FileType,
                DownloadUrl = latestOutput.FileUrl
            });
        }

        return artifacts
            .GroupBy(artifact => artifact.DownloadUrl, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();
    }

    private static HashSet<string> BuildAllowedRelativePaths(ViewerManifest? manifest, string extractDirectory)
    {
        var allowedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (manifest?.Layers is not null)
        {
            foreach (var layer in manifest.Layers)
            {
                var normalizedPath = NormalizeRelativePath(layer.SourcePath) ?? NormalizeRelativePath(layer.GeoJsonPath);
                if (normalizedPath is not null)
                {
                    allowedPaths.Add(normalizedPath);
                }
            }
        }

        if (manifest?.Artifacts is not null)
        {
            foreach (var artifact in manifest.Artifacts)
            {
                var normalizedPath = NormalizeRelativePath(artifact.RelativePath);
                if (normalizedPath is not null && File.Exists(Path.Combine(extractDirectory, normalizedPath.Replace('/', Path.DirectorySeparatorChar))))
                {
                    allowedPaths.Add(normalizedPath);
                }
            }
        }

        foreach (var relativePath in GetFallbackArtifactPaths(extractDirectory))
        {
            allowedPaths.Add(relativePath);
        }

        return allowedPaths;
    }

    private static DueDiligenceMapLegendItemViewModel ToLegendItem(ViewerLegendItem item)
        => new()
        {
            Label = item.Label,
            Value = item.Value,
            Style = item.Style is not null
                ? ToStyle(item.Style)
                : ToStyle(new ViewerStyleDefinition
                {
                    Kind = !string.IsNullOrWhiteSpace(item.Hatch)
                        ? "hatch"
                        : item.LineWidth.HasValue ? "line" : "fill",
                    Color = item.Color,
                    LineWidth = item.LineWidth,
                    Hatch = item.Hatch,
                    Opacity = item.Opacity
                })
        };

    private static DueDiligenceMapRendererViewModel? BuildRenderer(ViewerSymbology symbology, ViewerLayer layer)
    {
        if (string.Equals(symbology.Mode, "single", StringComparison.OrdinalIgnoreCase))
        {
            return symbology.Style is null
                ? null
                : new DueDiligenceMapRendererViewModel
                {
                    Type = "single",
                    ValueField = InferValueField(layer),
                    Style = ToStyle(symbology.Style)
                };
        }

        var categories = new List<DueDiligenceMapRendererCategoryViewModel>();
        if (symbology.Styles is not null)
        {
            var orderedKeys = symbology.DisplayOrder?.ToList() ?? symbology.Styles.Keys.ToList();

            foreach (var key in orderedKeys)
            {
                if (!symbology.Styles.TryGetValue(key, out var styleValue))
                {
                    continue;
                }

                var style = ParseStyleDefinition(styleValue);
                if (style is null)
                {
                    continue;
                }

                categories.Add(new DueDiligenceMapRendererCategoryViewModel
                {
                    Value = key,
                    Label = symbology.Labels is not null && symbology.Labels.TryGetValue(key, out var label)
                        ? label
                        : !string.IsNullOrWhiteSpace(style.Label) ? style.Label : key,
                    Style = ToStyle(style)
                });
            }
        }

        return new DueDiligenceMapRendererViewModel
        {
            Type = "categories",
            ValueField = InferValueField(layer),
            Categories = categories.ToArray()
        };
    }

    private static ViewerStyleDefinition? ParseStyleDefinition(JsonElement styleValue)
    {
        if (styleValue.ValueKind == JsonValueKind.String)
        {
            return new ViewerStyleDefinition { Color = styleValue.GetString() };
        }

        if (styleValue.ValueKind == JsonValueKind.Object)
        {
            return JsonSerializer.Deserialize<ViewerStyleDefinition>(styleValue.GetRawText(), JsonOptions);
        }

        return null;
    }

    private static DueDiligenceMapRendererViewModel ToRenderer(ViewerRenderer renderer)
        => new()
        {
            Type = string.IsNullOrWhiteSpace(renderer.Type) ? "single" : renderer.Type,
            ValueField = renderer.ValueField,
            Style = renderer.Style is null ? null : ToStyle(renderer.Style),
            Categories = renderer.Categories?
                .Select(category => new DueDiligenceMapRendererCategoryViewModel
                {
                    Value = category.Value,
                    Label = category.Label,
                    Style = ToStyle(category.Style ?? new ViewerStyle())
                })
                .ToArray() ?? []
        };

    private static DueDiligenceMapStyleViewModel ToStyle(ViewerStyle style)
        => new()
        {
            StrokeColor = style.StrokeColor,
            FillColor = style.FillColor,
            StrokeWidth = style.StrokeWidth,
            FillOpacity = style.FillOpacity,
            LineDashPattern = style.LineDashPattern,
            PatternName = style.PatternName,
            PointRadius = style.PointRadius
        };

    private static DueDiligenceMapStyleViewModel ToStyle(ViewerStyleDefinition style)
    {
        var kind = string.IsNullOrWhiteSpace(style.Kind) ? InferStyleKind(style) : style.Kind;
        var isLine = string.Equals(kind, "line", StringComparison.OrdinalIgnoreCase) || string.Equals(kind, "outline", StringComparison.OrdinalIgnoreCase);
        var isHatch = string.Equals(kind, "hatch", StringComparison.OrdinalIgnoreCase);

        return new DueDiligenceMapStyleViewModel
        {
            StrokeColor = isLine || isHatch ? style.Color : null,
            FillColor = string.Equals(kind, "fill", StringComparison.OrdinalIgnoreCase) || isHatch ? style.Color : null,
            StrokeWidth = style.LineWidth ?? 1,
            FillOpacity = style.Opacity ?? (isHatch ? 0.15 : 0.35),
            PatternName = isHatch ? string.IsNullOrWhiteSpace(style.Hatch) ? "diagonal-stripe" : style.Hatch : null
        };
    }

    private static string BuildViewerFileUrl(int reportRequestId, string relativePath, string? cacheToken = null)
    {
        var encodedPath = string.Join(
            "/",
            relativePath
                .Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Select(Uri.EscapeDataString));
        var viewerPath = $"/duediligence/reportrequests/{reportRequestId}/viewer/files/{encodedPath}";
        return string.IsNullOrWhiteSpace(cacheToken)
            ? viewerPath
            : $"{viewerPath}?v={Uri.EscapeDataString(cacheToken)}";
    }

    private static string? NormalizeRelativePath(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return null;
        }

        var normalized = relativePath
            .Replace('\\', '/')
            .Trim()
            .TrimStart('/');

        if (string.IsNullOrWhiteSpace(normalized)
            || Path.IsPathRooted(normalized)
            || normalized.Split('/').Any(segment => segment == ".."))
        {
            return null;
        }

        return normalized;
    }

    private static string? ResolveLayerRelativePath(string extractDirectory, ViewerLayer layer)
    {
        var candidate = layer.GeoJsonPath ?? layer.SourcePath;
        if (string.IsNullOrWhiteSpace(candidate))
        {
            return null;
        }

        if (Path.IsPathRooted(candidate))
        {
            var fullPath = Path.GetFullPath(candidate);
            if (!fullPath.StartsWith(Path.GetFullPath(extractDirectory), StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return NormalizeRelativePath(Path.GetRelativePath(extractDirectory, fullPath));
        }

        return NormalizeRelativePath(candidate);
    }

    private static string ResolveGeometryType(ViewerLayer layer)
    {
        if (!string.IsNullOrWhiteSpace(layer.GeometryType))
        {
            return layer.GeometryType;
        }

        if (layer.GeometryTypes is { Count: > 0 })
        {
            return layer.GeometryTypes[0];
        }

        return layer.SourceType switch
        {
            "contours" => "LineString",
            "roads" => "LineString",
            _ => "Polygon"
        };
    }

    private static string ResolveLayerGroup(ViewerLayer layer)
        => string.Equals(layer.SourceType, "aoi", StringComparison.OrdinalIgnoreCase) ? "AOI" : "Results";

    private static int ResolveZIndex(ViewerLayer layer)
        => layer.SourceType switch
        {
            "aoi" => 1000,
            "roads" => 700,
            "contours" => 500,
            _ => 400
        };

    private static string? InferValueField(ViewerLayer layer)
        => layer.Id switch
        {
            "fema_flood_zones" => "viewer_zone_key",
            "wetlands" => "WET_TYPE",
            "soils" => "hsg",
            "roads" => "road_class",
            "endangered_species" => "LISTING_ST",
            "contours" => "contour_type",
            _ => null
        };

    private static string InferStyleKind(ViewerStyleDefinition style)
    {
        if (!string.IsNullOrWhiteSpace(style.Hatch))
        {
            return "hatch";
        }

        return style.LineWidth.HasValue && !style.Opacity.HasValue ? "line" : "fill";
    }

    private static IEnumerable<string> GetFallbackArtifactPaths(string extractDirectory)
    {
        var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf",
            ".docx",
            ".md",
            ".xlsx"
        };

        foreach (var file in Directory.EnumerateFiles(extractDirectory, "*", SearchOption.AllDirectories))
        {
            if (!allowedExtensions.Contains(Path.GetExtension(file)))
            {
                continue;
            }

            if (file.Contains($"{Path.DirectorySeparatorChar}layers{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var relativePath = NormalizeRelativePath(Path.GetRelativePath(extractDirectory, file));
            if (relativePath is not null)
            {
                yield return relativePath;
            }
        }
    }

    private static string ResolveContentType(string path)
    {
        if (path.EndsWith(".geojson", StringComparison.OrdinalIgnoreCase))
        {
            return "application/geo+json";
        }

        return ContentTypeProvider.TryGetContentType(path, out var contentType)
            ? contentType
            : "application/octet-stream";
    }

    private static FileExtensionContentTypeProvider CreateContentTypeProvider()
    {
        var provider = new FileExtensionContentTypeProvider();
        provider.Mappings[".geojson"] = "application/geo+json";
        return provider;
    }

    private void TryDeleteDirectory(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Failed to delete due diligence viewer cache directory {Directory}", directory);
        }
    }

    private sealed class LoadedViewerPackage
    {
        public required string ExtractDirectory { get; init; }
        public JsonElement? AnalysisResults { get; init; }
        public required List<DueDiligenceMapLayerViewModel> Layers { get; init; }
        public required List<DueDiligenceViewerArtifactDownloadViewModel> Artifacts { get; init; }
        public required List<string> Warnings { get; init; }
        public required HashSet<string> AllowedRelativePaths { get; init; }
    }

    private sealed class ViewerManifest
    {
        [JsonPropertyName("layers")]
        public List<ViewerLayer> Layers { get; set; } = [];

        [JsonPropertyName("artifacts")]
        public List<ViewerArtifact> Artifacts { get; set; } = [];
    }

    private sealed class ViewerLayer
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("label")]
        public string? Label { get; set; }

        [JsonPropertyName("group")]
        public string? Group { get; set; }

        [JsonPropertyName("source_type")]
        public string? SourceType { get; set; }

        [JsonPropertyName("geometry_type")]
        public string? GeometryType { get; set; }

        [JsonPropertyName("geometryType")]
        public string? GeometryTypeCamel
        {
            get => GeometryType;
            set => GeometryType = value;
        }

        [JsonPropertyName("source_path")]
        public string? SourcePath { get; set; }

        [JsonPropertyName("sourcePath")]
        public string? SourcePathCamel
        {
            get => SourcePath;
            set => SourcePath = value;
        }

        [JsonPropertyName("geojson_path")]
        public string? GeoJsonPath { get; set; }

        [JsonPropertyName("geojsonPath")]
        public string? GeoJsonPathCamel
        {
            get => GeoJsonPath;
            set => GeoJsonPath = value;
        }

        [JsonPropertyName("status")]
        public string? Status { get; set; }

        [JsonPropertyName("visible_by_default")]
        public bool VisibleByDefault { get; set; }

        [JsonPropertyName("visibleByDefault")]
        public bool VisibleByDefaultCamel
        {
            get => VisibleByDefault;
            set => VisibleByDefault = value;
        }

        [JsonPropertyName("z_index")]
        public int ZIndex { get; set; }

        [JsonPropertyName("zIndex")]
        public int ZIndexCamel
        {
            get => ZIndex;
            set => ZIndex = value;
        }

        [JsonPropertyName("legend_items")]
        public List<ViewerLegendItem>? LegendItems { get; set; }

        [JsonPropertyName("legendItems")]
        public List<ViewerLegendItem>? LegendItemsCamel
        {
            get => LegendItems;
            set => LegendItems = value;
        }

        [JsonPropertyName("renderer")]
        public ViewerRenderer? Renderer { get; set; }

        [JsonPropertyName("geometry_types")]
        public List<string>? GeometryTypes { get; set; }

        [JsonPropertyName("symbology")]
        public ViewerSymbology? Symbology { get; set; }
    }

    private sealed class ViewerArtifact
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("kind")]
        public string? Kind { get; set; }

        [JsonPropertyName("relative_path")]
        public string RelativePath { get; set; } = string.Empty;

        [JsonPropertyName("relativePath")]
        public string RelativePathCamel
        {
            get => RelativePath;
            set => RelativePath = value;
        }

        [JsonPropertyName("content_type")]
        public string? ContentType { get; set; }

        [JsonPropertyName("contentType")]
        public string? ContentTypeCamel
        {
            get => ContentType;
            set => ContentType = value;
        }
    }

    private sealed class ViewerLegendItem
    {
        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;

        [JsonPropertyName("value")]
        public string? Value { get; set; }

        [JsonPropertyName("style")]
        public ViewerStyle? Style { get; set; }

        [JsonPropertyName("color")]
        public string? Color { get; set; }

        [JsonPropertyName("line_width")]
        public double? LineWidth { get; set; }

        [JsonPropertyName("hatch")]
        public string? Hatch { get; set; }

        [JsonPropertyName("opacity")]
        public double? Opacity { get; set; }
    }

    private sealed class ViewerRenderer
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("value_field")]
        public string? ValueField { get; set; }

        [JsonPropertyName("valueField")]
        public string? ValueFieldCamel
        {
            get => ValueField;
            set => ValueField = value;
        }

        [JsonPropertyName("style")]
        public ViewerStyle? Style { get; set; }

        [JsonPropertyName("categories")]
        public List<ViewerRendererCategory>? Categories { get; set; }
    }

    private sealed class ViewerRendererCategory
    {
        [JsonPropertyName("value")]
        public string? Value { get; set; }

        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;

        [JsonPropertyName("style")]
        public ViewerStyle? Style { get; set; }
    }

    private sealed class ViewerSymbology
    {
        [JsonPropertyName("mode")]
        public string? Mode { get; set; }

        [JsonPropertyName("style")]
        public ViewerStyleDefinition? Style { get; set; }

        [JsonPropertyName("styles")]
        public Dictionary<string, JsonElement>? Styles { get; set; }

        [JsonPropertyName("labels")]
        public Dictionary<string, string>? Labels { get; set; }

        [JsonPropertyName("display_order")]
        public List<string>? DisplayOrder { get; set; }
    }

    private sealed class ViewerStyleDefinition
    {
        [JsonPropertyName("kind")]
        public string? Kind { get; set; }

        [JsonPropertyName("label")]
        public string? Label { get; set; }

        [JsonPropertyName("color")]
        public string? Color { get; set; }

        [JsonPropertyName("line_width")]
        public double? LineWidth { get; set; }

        [JsonPropertyName("opacity")]
        public double? Opacity { get; set; }

        [JsonPropertyName("hatch")]
        public string? Hatch { get; set; }
    }

    private sealed class ViewerStyle
    {
        [JsonPropertyName("stroke_color")]
        public string? StrokeColor { get; set; }

        [JsonPropertyName("strokeColor")]
        public string? StrokeColorCamel
        {
            get => StrokeColor;
            set => StrokeColor = value;
        }

        [JsonPropertyName("fill_color")]
        public string? FillColor { get; set; }

        [JsonPropertyName("fillColor")]
        public string? FillColorCamel
        {
            get => FillColor;
            set => FillColor = value;
        }

        [JsonPropertyName("stroke_width")]
        public double StrokeWidth { get; set; } = 1;

        [JsonPropertyName("strokeWidth")]
        public double StrokeWidthCamel
        {
            get => StrokeWidth;
            set => StrokeWidth = value;
        }

        [JsonPropertyName("fill_opacity")]
        public double FillOpacity { get; set; } = 0.35;

        [JsonPropertyName("fillOpacity")]
        public double FillOpacityCamel
        {
            get => FillOpacity;
            set => FillOpacity = value;
        }

        [JsonPropertyName("line_dash_pattern")]
        public string? LineDashPattern { get; set; }

        [JsonPropertyName("lineDashPattern")]
        public string? LineDashPatternCamel
        {
            get => LineDashPattern;
            set => LineDashPattern = value;
        }

        [JsonPropertyName("pattern_name")]
        public string? PatternName { get; set; }

        [JsonPropertyName("patternName")]
        public string? PatternNameCamel
        {
            get => PatternName;
            set => PatternName = value;
        }

        [JsonPropertyName("point_radius")]
        public double? PointRadius { get; set; }

        [JsonPropertyName("pointRadius")]
        public double? PointRadiusCamel
        {
            get => PointRadius;
            set => PointRadius = value;
        }
    }
}
