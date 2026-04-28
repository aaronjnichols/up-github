using System.Text.Json.Serialization;

namespace UnifiedPlatform.Service.Models.DueDiligence
{
    internal class Configuration
    {
        [JsonPropertyName("aoi_path")]
        public string AoiPath { get; set; } = string.Empty;

        [JsonPropertyName("output_dir")]
        public string OutputDir { get; set; } = string.Empty;

        [JsonPropertyName("ProjectName")]
        public string ProjectName { get; set; } = string.Empty;

        [JsonPropertyName("ProjectNumber")]
        public string ProjectNumber { get; set; } = string.Empty;

        [JsonPropertyName("CompanyName")]
        public string CompanyName { get; set; } = string.Empty;

        [JsonPropertyName("DrawnBy")]
        public string DrawnBy { get; set; } = string.Empty;

        [JsonPropertyName("LogoUrl")]
        public string LogoUrl { get; set; } = string.Empty;

        [JsonPropertyName("MapScale")]
        public int MapScale { get; set; }

        [JsonPropertyName("IncludeReport")]
        public bool IncludeReport { get; set; }

        [JsonPropertyName("ReportPrompts")]
        public Dictionary<string, string>? ReportPrompts { get; set; }

        [JsonPropertyName("datasets")]
        public List<Dataset> Datasets { get; set; } = new();

        [JsonPropertyName("exhibits")]
        public List<Exhibit> Exhibits { get; set; } = new();
    }

    internal class Dataset
    {
        [JsonPropertyName("code")]
        public required string Code { get; set; }

        [JsonPropertyName("options")]
        public object? Options { get; set; }
    }

    internal class Exhibit
    {
        [JsonPropertyName("code")]
        public required string Code { get; set; }

        [JsonPropertyName("options")]
        public object? Options { get; set; }
    }
}
