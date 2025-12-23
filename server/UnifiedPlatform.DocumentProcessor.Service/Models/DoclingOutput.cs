using System.Text.Json.Serialization;

namespace UnifiedPlatform.DocumentProcessor.Service.Models
{
    public record DoclingOutput
    {
        [JsonPropertyName("source")]
        public string Source { get; init; } = string.Empty;

        [JsonPropertyName("chunks")]
        public List<DoclingChunk> Chunks { get; init; } = new();

        [JsonPropertyName("used_docling")]
        public bool UsedDocling { get; init; }

        [JsonPropertyName("config")]
        public DoclingConfig Config { get; init; } = new();
    }

    public record DoclingChunk
    {
        [JsonPropertyName("id")]
        public int Id { get; init; }

        [JsonPropertyName("text")]
        public string Text { get; init; } = string.Empty;

        [JsonPropertyName("meta")]
        public DoclingMeta? Meta { get; init; }

        [JsonPropertyName("element_type")]
        public string? ElementType { get; init; }
    }

    public record DoclingMeta
    {
        [JsonPropertyName("schema_name")]
        public string SchemaName { get; init; } = string.Empty;

        [JsonPropertyName("version")]
        public string Version { get; init; } = string.Empty;

        [JsonPropertyName("doc_items")]
        public List<DocItem> DocItems { get; init; } = new();

        [JsonPropertyName("headings")]
        public List<string>? Headings { get; init; }

        [JsonPropertyName("captions")]
        public List<string>? Captions { get; init; }

        [JsonPropertyName("origin")]
        public DocOrigin? Origin { get; init; }
    }

    public record DocItem
    {
        [JsonPropertyName("self_ref")]
        public string SelfRef { get; init; } = string.Empty;

        [JsonPropertyName("parent")]
        public DocItemParent? Parent { get; init; }

        [JsonPropertyName("children")]
        public List<object> Children { get; init; } = new();

        [JsonPropertyName("content_layer")]
        public string ContentLayer { get; init; } = string.Empty;

        [JsonPropertyName("meta")]
        public object? Meta { get; init; }

        [JsonPropertyName("label")]
        public string Label { get; init; } = string.Empty;

        [JsonPropertyName("prov")]
        public List<DocItemProv> Prov { get; init; } = new();
    }

    public record DocItemParent
    {
        [JsonPropertyName("cref")]
        public string CRef { get; init; } = string.Empty;
    }

    public record DocItemProv
    {
        [JsonPropertyName("page_no")]
        public int PageNo { get; init; }

        [JsonPropertyName("bbox")]
        public BBox? BBox { get; init; }

        [JsonPropertyName("charspan")]
        public List<int> CharSpan { get; init; } = new();
    }

    public record BBox
    {
        [JsonPropertyName("l")]
        public double L { get; init; }

        [JsonPropertyName("t")]
        public double T { get; init; }

        [JsonPropertyName("r")]
        public double R { get; init; }

        [JsonPropertyName("b")]
        public double B { get; init; }

        [JsonPropertyName("coord_origin")]
        public string CoordOrigin { get; init; } = string.Empty;
    }

    public record DocOrigin
    {
        [JsonPropertyName("mimetype")]
        public string MimeType { get; init; } = string.Empty;

        [JsonPropertyName("binary_hash")]
        public ulong BinaryHash { get; init; }

        [JsonPropertyName("filename")]
        public string FileName { get; init; } = string.Empty;

        [JsonPropertyName("uri")]
        public string? Uri { get; init; }
    }

    public record DoclingConfig
    {
        [JsonPropertyName("chunking_strategy")]
        public string ChunkingStrategy { get; init; } = string.Empty;

        [JsonPropertyName("max_chunk_tokens")]
        public int MaxChunkTokens { get; init; }

        [JsonPropertyName("preserve_structure")]
        public bool PreserveStructure { get; init; }

        [JsonPropertyName("pdf_table_handling")]
        public string PdfTableHandling { get; init; } = string.Empty;

        [JsonPropertyName("ocr_enabled")]
        public bool OcrEnabled { get; init; }

        [JsonPropertyName("export_format")]
        public string ExportFormat { get; init; } = string.Empty;
    }

    public record PythonProgress
    {
        [JsonPropertyName("type")]
        public string Type { get; init; } = string.Empty;

        [JsonPropertyName("message")]
        public string Message { get; init; } = string.Empty;

        [JsonPropertyName("percentage")]
        public double? Percentage { get; init; }
    }
}
