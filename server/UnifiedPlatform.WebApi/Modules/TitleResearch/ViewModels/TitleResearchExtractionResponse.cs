using System.Text.Json.Serialization;

namespace UnifiedPlatform.WebApi.Modules.TitleResearch.ViewModels;

public sealed record TitleResearchExtractionResponse
{
    [JsonPropertyName("schema_version")]
    public string? SchemaVersion { get; init; }

    [JsonPropertyName("parcel_id")]
    public string? ParcelId { get; init; }

    [JsonPropertyName("records")]
    public IReadOnlyList<TitleResearchRecord> Records { get; init; } = [];
}

public sealed record TitleResearchRecord
{
    [JsonPropertyName("instrument")]
    public string? Instrument { get; init; }

    [JsonPropertyName("book")]
    public string? Book { get; init; }

    [JsonPropertyName("page")]
    public string? Page { get; init; }

    [JsonPropertyName("reception")]
    public string? Reception { get; init; }

    [JsonPropertyName("document_date")]
    public string? DocumentDate { get; init; }

    [JsonPropertyName("filing_date")]
    public string? FilingDate { get; init; }

    [JsonPropertyName("grantor")]
    public string? Grantor { get; init; }

    [JsonPropertyName("grantee")]
    public string? Grantee { get; init; }

    [JsonPropertyName("legal_description")]
    public string? LegalDescription { get; init; }

    [JsonPropertyName("comments")]
    public string? Comments { get; init; }

    [JsonPropertyName("field_bboxes")]
    public Dictionary<string, TitleResearchBoundingBox?>? FieldBoundingBoxes { get; init; }
}

public sealed record TitleResearchBoundingBox
{
    [JsonPropertyName("page")]
    public int Page { get; init; }

    [JsonPropertyName("x")]
    public double X { get; init; }

    [JsonPropertyName("y")]
    public double Y { get; init; }

    [JsonPropertyName("width")]
    public double Width { get; init; }

    [JsonPropertyName("height")]
    public double Height { get; init; }

    [JsonPropertyName("x1")]
    public double? X1 { get; init; }

    [JsonPropertyName("y1")]
    public double? Y1 { get; init; }

    [JsonPropertyName("x2")]
    public double? X2 { get; init; }

    [JsonPropertyName("y2")]
    public double? Y2 { get; init; }
}
