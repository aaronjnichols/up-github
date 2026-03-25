using System.Text.Json;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels
{
    public class DueDiligenceViewerResponse
    {
        public required DueDiligenceReportRequestViewModel Request { get; set; }
        public required string RequestStatus { get; set; }
        public JsonElement? AnalysisResults { get; set; }
        public DueDiligenceMapLayerViewModel[] LayerCatalog { get; set; } = [];
        public DueDiligenceViewerArtifactDownloadViewModel[] ArtifactDownloads { get; set; } = [];
        public bool ChatEnabled { get; set; }
        public string[] Warnings { get; set; } = [];
    }

    public class DueDiligenceMapLayerViewModel
    {
        public required string Id { get; set; }
        public required string Name { get; set; }
        public required string Group { get; set; }
        public required string GeometryType { get; set; }
        public required string SourceUrl { get; set; }
        public bool VisibleByDefault { get; set; }
        public int ZIndex { get; set; }
        public DueDiligenceMapLegendItemViewModel[] LegendItems { get; set; } = [];
        public DueDiligenceMapRendererViewModel? Renderer { get; set; }
    }

    public class DueDiligenceMapLegendItemViewModel
    {
        public required string Label { get; set; }
        public string? Value { get; set; }
        public required DueDiligenceMapStyleViewModel Style { get; set; }
    }

    public class DueDiligenceMapRendererViewModel
    {
        public required string Type { get; set; }
        public string? ValueField { get; set; }
        public DueDiligenceMapStyleViewModel? Style { get; set; }
        public DueDiligenceMapRendererCategoryViewModel[] Categories { get; set; } = [];
    }

    public class DueDiligenceMapRendererCategoryViewModel
    {
        public string? Value { get; set; }
        public required string Label { get; set; }
        public required DueDiligenceMapStyleViewModel Style { get; set; }
    }

    public class DueDiligenceMapStyleViewModel
    {
        public string? StrokeColor { get; set; }
        public string? FillColor { get; set; }
        public double StrokeWidth { get; set; }
        public double FillOpacity { get; set; }
        public string? LineDashPattern { get; set; }
        public string? PatternName { get; set; }
        public double? PointRadius { get; set; }
    }

    public class DueDiligenceViewerArtifactDownloadViewModel
    {
        public required string Id { get; set; }
        public required string Name { get; set; }
        public required string Kind { get; set; }
        public required string ContentType { get; set; }
        public required string DownloadUrl { get; set; }
    }
}
