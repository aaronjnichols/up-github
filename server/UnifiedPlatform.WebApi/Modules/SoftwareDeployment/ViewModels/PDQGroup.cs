using System.Text.Json.Serialization;

namespace UnifiedPlatform.WebApi.Modules.SoftwareDeployment.ViewModels;

public class PDQGroup
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("insertedAt")]
    public required string InsertedAt { get; init; }

    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("source")]
    public required string Source { get; init; }

    [JsonPropertyName("type")]
    public required string Type { get; init; }
}
