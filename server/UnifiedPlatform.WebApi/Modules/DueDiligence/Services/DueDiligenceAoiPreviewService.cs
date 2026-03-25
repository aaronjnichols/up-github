using System.Buffers;
using System.Text.Json;
using System.Text.Json.Serialization;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence.Services;

public interface IDueDiligenceAoiPreviewService
{
    Task<DueDiligenceAoiPreviewResponse> PreviewAsync(DueDiligenceAoiPreviewRequest request, CancellationToken cancellationToken = default);
}

public class DueDiligenceAoiPreviewService(
    IPythonScriptRunner pythonScriptRunner,
    IFileService fileService,
    IHostEnvironment hostEnvironment,
    ILogger<DueDiligenceAoiPreviewService> logger) : IDueDiligenceAoiPreviewService
{
    private const string DueDiligenceContainerName = "duediligence";
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<DueDiligenceAoiPreviewResponse> PreviewAsync(DueDiligenceAoiPreviewRequest request, CancellationToken cancellationToken = default)
    {
        if (request.UploadedFileAttachmentId is null && request.DrawnGeoJson is null)
        {
            throw new ArgumentException("Either an uploaded AOI file or drawn GeoJSON is required.", nameof(request));
        }

        if (request.UploadedFileAttachmentId is not null && request.DrawnGeoJson is not null)
        {
            throw new ArgumentException("Only one AOI source can be previewed at a time.", nameof(request));
        }

        if (request.UploadedFileAttachmentId is not null && string.IsNullOrWhiteSpace(request.UploadedAttachmentUniqueId))
        {
            throw new ArgumentException("The uploaded AOI preview token is required.", nameof(request));
        }

        var workingDirectory = CreateWorkingDirectory();

        try
        {
            var inputPath = request.UploadedFileAttachmentId is not null
                ? await WriteUploadedFileAsync(
                    request.UploadedFileAttachmentId.Value,
                    request.UploadedAttachmentUniqueId!,
                    request.UploadedFileName,
                    workingDirectory,
                    cancellationToken)
                : await WriteDrawnGeoJsonAsync(request.DrawnGeoJson!.Value, workingDirectory, cancellationToken);

            var exitCode = await pythonScriptRunner.RunModuleAsync(new PythonModuleOptions
            {
                PythonPath = pythonScriptRunner.GetPythonPath(),
                WorkingDirectory = GetDueDiligenceAgentWorkingDirectory(),
                ModuleName = "due_diligence_agent.cli.preview_aoi",
                Arguments = $"\"{inputPath}\" --output \"{workingDirectory}\"",
                OnOutput = message => logger.LogInformation("{Message}", message),
                OnError = message => logger.LogError("{Message}", message),
                StoppingToken = cancellationToken
            });

            var boundsPath = Path.Combine(workingDirectory, "aoi_bounds.json");
            var geometryPath = Path.Combine(workingDirectory, "normalized_aoi.geojson");

            if (exitCode != 0 || !File.Exists(boundsPath) || !File.Exists(geometryPath))
            {
                throw new InvalidOperationException("AOI preview generation failed.");
            }

            return await BuildResponseAsync(
                boundsPath,
                geometryPath,
                request.UploadedFileAttachmentId is not null ? "upload" : "draw",
                request.UploadedFileName,
                cancellationToken);
        }
        finally
        {
            TryDeleteDirectory(workingDirectory);
        }
    }

    private static async Task<DueDiligenceAoiPreviewResponse> BuildResponseAsync(
        string boundsPath,
        string geometryPath,
        string sourceMode,
        string? sourceFileName,
        CancellationToken cancellationToken)
    {
        var boundsPayload = JsonSerializer.Deserialize<AoiBoundsPayload>(
            await File.ReadAllTextAsync(boundsPath, cancellationToken),
            JsonOptions);
        if (boundsPayload is null || boundsPayload.Bounds is null)
        {
            throw new InvalidOperationException("AOI preview bounds could not be parsed.");
        }

        using var geometryDocument = JsonDocument.Parse(await File.ReadAllTextAsync(geometryPath, cancellationToken));
        var geometryRoot = geometryDocument.RootElement.Clone();
        var geometryType = GetGeometryType(geometryRoot);
        var warnings = boundsPayload.WasPolygonized
            ? new[] { "The uploaded boundary was polygonized to create a valid AOI." }
            : Array.Empty<string>();

        return new DueDiligenceAoiPreviewResponse
        {
            Geometry = geometryRoot,
            Bounds = new DueDiligenceMapBoundsViewModel
            {
                West = boundsPayload.Bounds.MinX,
                South = boundsPayload.Bounds.MinY,
                East = boundsPayload.Bounds.MaxX,
                North = boundsPayload.Bounds.MaxY
            },
            Warnings = warnings,
            Metadata = new DueDiligenceAoiPreviewMetadataViewModel
            {
                SourceMode = sourceMode,
                SourceFileName = sourceFileName,
                GeometryType = geometryType,
                FeatureCount = boundsPayload.FeatureCount,
                WasPolygonized = boundsPayload.WasPolygonized,
                AreaSquareMeters = boundsPayload.AreaAcres is null ? null : boundsPayload.AreaAcres * 4046.8564224,
                CentroidLongitude = boundsPayload.Center?.Longitude,
                CentroidLatitude = boundsPayload.Center?.Latitude
            }
        };
    }

    private async Task<string> WriteUploadedFileAsync(
        int attachmentId,
        string uploadedAttachmentUniqueId,
        string? fileName,
        string workingDirectory,
        CancellationToken cancellationToken)
    {
        var attachmentMetadata = await fileService.GetAttachment(attachmentId);
        if (attachmentMetadata is null)
        {
            throw new ArgumentException($"Uploaded AOI file with attachment id '{attachmentId}' was not found.", nameof(attachmentId));
        }

        if (!Guid.TryParse(uploadedAttachmentUniqueId, out var expectedUniqueId)
            || attachmentMetadata.UniqueId != expectedUniqueId)
        {
            throw new InvalidOperationException("The uploaded AOI preview token is invalid.");
        }

        var attachment = await fileService.DownloadAttachment(DueDiligenceContainerName, attachmentId);
        if (attachment is null)
        {
            throw new ArgumentException($"Uploaded AOI file with attachment id '{attachmentId}' was not found.", nameof(attachmentId));
        }

        var safeFileName = GetSafeFileName(fileName, attachment);
        var inputPath = Path.Combine(workingDirectory, safeFileName);
        await File.WriteAllBytesAsync(inputPath, attachment.Bytes.ToArray(), cancellationToken);
        return inputPath;
    }

    private static async Task<string> WriteDrawnGeoJsonAsync(
        JsonElement drawnGeoJson,
        string workingDirectory,
        CancellationToken cancellationToken)
    {
        var normalizedGeoJson = NormalizeDrawnGeoJson(drawnGeoJson);
        var inputPath = Path.Combine(workingDirectory, "drawn-aoi.geojson");
        await File.WriteAllTextAsync(inputPath, normalizedGeoJson.GetRawText(), cancellationToken);
        return inputPath;
    }

    private static string GetSafeFileName(string? requestedFileName, FileContent attachment)
    {
        var candidate = string.IsNullOrWhiteSpace(requestedFileName)
            ? attachment.FileName
            : requestedFileName;

        candidate = Path.GetFileName(candidate.Trim());
        return string.IsNullOrWhiteSpace(candidate) ? "uploaded-aoi.dat" : candidate;
    }

    private static string CreateWorkingDirectory()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            "UnifiedPlatform",
            "due-diligence-preview",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private string GetDueDiligenceAgentWorkingDirectory()
    {
        var currentDirectory = hostEnvironment.ContentRootPath;

        for (var depth = 0; depth < 10; depth++)
        {
            var candidate = Path.Combine(
                currentDirectory,
                "server",
                "UnifiedPlatform.Service",
                "scripts",
                "due_diligence_agent",
                "src");

            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            var parent = Directory.GetParent(currentDirectory);
            if (parent is null)
            {
                break;
            }

            currentDirectory = parent.FullName;
        }

        throw new DirectoryNotFoundException("Unable to locate the due diligence python agent source directory.");
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch
        {
        }
    }

    private static string GetGeometryType(JsonElement geometryRoot)
    {
        if (geometryRoot.ValueKind == JsonValueKind.Object
            && geometryRoot.TryGetProperty("features", out var features)
            && features.ValueKind == JsonValueKind.Array)
        {
            var firstFeature = features.EnumerateArray().FirstOrDefault();
            if (firstFeature.ValueKind == JsonValueKind.Object
                && firstFeature.TryGetProperty("geometry", out var geometry)
                && geometry.ValueKind == JsonValueKind.Object
                && geometry.TryGetProperty("type", out var geometryType))
            {
                return geometryType.GetString() ?? "Polygon";
            }
        }

        if (geometryRoot.ValueKind == JsonValueKind.Object
            && geometryRoot.TryGetProperty("type", out var rootType))
        {
            return rootType.GetString() ?? "Polygon";
        }

        return "Polygon";
    }

    private static JsonElement NormalizeDrawnGeoJson(JsonElement drawnGeoJson)
    {
        if (drawnGeoJson.ValueKind != JsonValueKind.Object
            || !drawnGeoJson.TryGetProperty("type", out var typeProperty))
        {
            throw new InvalidOperationException("The drawn AOI must be valid GeoJSON.");
        }

        var type = typeProperty.GetString();
        if (string.Equals(type, "FeatureCollection", StringComparison.OrdinalIgnoreCase))
        {
            return drawnGeoJson.Clone();
        }

        if (!string.Equals(type, "Feature", StringComparison.OrdinalIgnoreCase)
            && !IsSupportedDrawnGeometryType(type))
        {
            throw new InvalidOperationException(
                "The drawn AOI must be a GeoJSON feature collection, feature, polygon, or multipolygon.");
        }

        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("type", "FeatureCollection");
            writer.WritePropertyName("features");
            writer.WriteStartArray();

            if (string.Equals(type, "Feature", StringComparison.OrdinalIgnoreCase))
            {
                drawnGeoJson.WriteTo(writer);
            }
            else
            {
                writer.WriteStartObject();
                writer.WriteString("type", "Feature");
                writer.WritePropertyName("properties");
                writer.WriteStartObject();
                writer.WriteEndObject();
                writer.WritePropertyName("geometry");
                drawnGeoJson.WriteTo(writer);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        using var document = JsonDocument.Parse(buffer.WrittenMemory);
        return document.RootElement.Clone();
    }

    private static bool IsSupportedDrawnGeometryType(string? type)
        => string.Equals(type, "Polygon", StringComparison.OrdinalIgnoreCase)
            || string.Equals(type, "MultiPolygon", StringComparison.OrdinalIgnoreCase);

    private sealed class AoiBoundsPayload
    {
        public AoiBoundsExtent? Bounds { get; set; }
        public AoiCenterPayload? Center { get; set; }

        [JsonPropertyName("area_acres")]
        public double? AreaAcres { get; set; }

        [JsonPropertyName("feature_count")]
        public int FeatureCount { get; set; }

        [JsonPropertyName("was_polygonized")]
        public bool WasPolygonized { get; set; }
    }

    private sealed class AoiBoundsExtent
    {
        [JsonPropertyName("minx")]
        public double MinX { get; set; }

        [JsonPropertyName("miny")]
        public double MinY { get; set; }

        [JsonPropertyName("maxx")]
        public double MaxX { get; set; }

        [JsonPropertyName("maxy")]
        public double MaxY { get; set; }
    }

    private sealed class AoiCenterPayload
    {
        public double Longitude { get; set; }
        public double Latitude { get; set; }
    }
}
