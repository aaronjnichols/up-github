using System.Text.Json.Serialization;

namespace UnifiedPlatform.DocumentProcessor.Service.Models
{
    public record EmbeddingRequest
    {
        [JsonPropertyName("input")]
        public string Input { get; init; } = string.Empty;

        [JsonPropertyName("model")]
        public string Model { get; init; } = string.Empty;
    }

    public record EmbeddingResponse
    {
        [JsonPropertyName("object")]
        public string Object { get; init; } = string.Empty;

        [JsonPropertyName("data")]
        public List<EmbeddingData> Data { get; init; } = new();

        [JsonPropertyName("model")]
        public string Model { get; init; } = string.Empty;

        [JsonPropertyName("usage")]
        public EmbeddingUsage Usage { get; init; } = new();
    }

    public record EmbeddingData
    {
        [JsonPropertyName("object")]
        public string Object { get; init; } = string.Empty;

        [JsonPropertyName("index")]
        public int Index { get; init; }

        [JsonPropertyName("embedding")]
        public List<float> Embedding { get; init; } = new();
    }

    public record EmbeddingUsage
    {
        [JsonPropertyName("prompt_tokens")]
        public int PromptTokens { get; init; }

        [JsonPropertyName("total_tokens")]
        public int TotalTokens { get; init; }
    }
}
