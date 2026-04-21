using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using ClosedXML.Attributes;

namespace UnifiedPlatform.Service.Models.TitleResearch;

public class ParcelData
{
    [JsonPropertyName("schema_version")]
    public string SchemaVersion { get; set; } = "1.0";

    [JsonPropertyName("parcel_id")]
    public string? ParcelId { get; set; }

    [JsonPropertyName("records")]
    public List<Record>? Records { get; set; }
}

public class Record
{
    [JsonPropertyName("instrument")]
    public string? Instrument { get; set; }

    [JsonPropertyName("book")]
    [RegularExpression(@"^[0-9]+$", ErrorMessage = "Digits only, no letters or hyphens.")]
    public string? Book { get; set; }

    [JsonPropertyName("page")]
    [RegularExpression(@"^[0-9]+$", ErrorMessage = "Digits only, no letters or hyphens.")]
    public string? Page { get; set; }

    [JsonPropertyName("reception")]
    public string? Reception { get; set; }

    [JsonPropertyName("document_date")]
    [RegularExpression(@"^\d{4}-\d{2}-\d{2}$")]
    public string? DocumentDate { get; set; }

    [JsonPropertyName("filing_date")]
    [RegularExpression(@"^\d{4}-\d{2}-\d{2}$")]
    public string? FilingDate { get; set; }

    [JsonPropertyName("grantor")]
    public string? Grantor { get; set; }

    [JsonPropertyName("grantee")]
    public string? Grantee { get; set; }

    [JsonPropertyName("legal_description")]
    public string? LegalDescription { get; set; }

    [JsonPropertyName("comments")]
    public string? Comments { get; set; }

    [JsonPropertyName("field_bboxes")]
    [XLColumn(Ignore = true)]
    public FieldBboxes? FieldBboxes { get; set; }
}

public class FieldBboxes
{
    [JsonPropertyName("instrument")]
    public Bbox? Instrument { get; set; }

    [JsonPropertyName("book")]
    public Bbox? Book { get; set; }

    [JsonPropertyName("page")]
    public Bbox? Page { get; set; }

    [JsonPropertyName("reception")]
    public Bbox? Reception { get; set; }

    [JsonPropertyName("document_date")]
    public Bbox? DocumentDate { get; set; }

    [JsonPropertyName("filing_date")]
    public Bbox? FilingDate { get; set; }

    [JsonPropertyName("grantor")]
    public Bbox? Grantor { get; set; }

    [JsonPropertyName("grantee")]
    public Bbox? Grantee { get; set; }

    [JsonPropertyName("legal_description")]
    public Bbox? LegalDescription { get; set; }
}

public class Bbox
{
    [JsonPropertyName("page")]
    [Range(1, int.MaxValue)]
    public int Page { get; set; }

    [JsonPropertyName("x")]
    [Range(0.0, 1.0)]
    public float X { get; set; }

    [JsonPropertyName("y")]
    [Range(0.0, 1.0)]
    public float Y { get; set; }

    [JsonPropertyName("width")]
    [Range(0.0, 1.0)]
    public float Width { get; set; }

    [JsonPropertyName("height")]
    [Range(0.0, 1.0)]
    public float Height { get; set; }
}
