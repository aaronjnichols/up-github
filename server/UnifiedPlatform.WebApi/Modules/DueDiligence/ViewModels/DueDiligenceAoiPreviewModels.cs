using System.Text.Json;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels
{
    public class DueDiligenceAoiPreviewRequest
    {
        public int? UploadedFileAttachmentId { get; set; }
        public string? UploadedAttachmentUniqueId { get; set; }
        public string? UploadedFileName { get; set; }
        public JsonElement? DrawnGeoJson { get; set; }
    }

    public class DueDiligenceAoiPreviewResponse
    {
        public JsonElement Geometry { get; set; }
        public required DueDiligenceMapBoundsViewModel Bounds { get; set; }
        public string[] Warnings { get; set; } = [];
        public required DueDiligenceAoiPreviewMetadataViewModel Metadata { get; set; }
    }

    public class DueDiligenceAoiPreviewMetadataViewModel
    {
        public required string SourceMode { get; set; }
        public string? SourceFileName { get; set; }
        public required string GeometryType { get; set; }
        public int FeatureCount { get; set; }
        public bool WasPolygonized { get; set; }
        public double? AreaSquareMeters { get; set; }
        public double? CentroidLongitude { get; set; }
        public double? CentroidLatitude { get; set; }
    }

    public class DueDiligenceMapBoundsViewModel
    {
        public double West { get; set; }
        public double South { get; set; }
        public double East { get; set; }
        public double North { get; set; }
    }
}
