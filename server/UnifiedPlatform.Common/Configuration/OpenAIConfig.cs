namespace UnifiedPlatform.Common.Configuration;

public class OpenAIConfig
{
    public required string EmbeddingEndpointUrl { get; set; }
    public required string ChatEndpointUrl { get; set; }
    public required string ApiKey { get; set; }
    public required string EmbeddingModel { get; set; }
    public required string ChatModel { get; set; }
}
