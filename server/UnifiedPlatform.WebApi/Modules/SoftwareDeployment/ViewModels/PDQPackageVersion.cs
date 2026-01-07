using System.Text.Json.Serialization;

namespace UnifiedPlatform.WebApi.Modules.SoftwareDeployment.ViewModels;

public class PDQPackageVersion
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("displayVersion")]
    public string? DisplayVersion { get; init; }

    [JsonPropertyName("releasedAt")]
    public required string ReleasedAt { get; init; }

    [JsonPropertyName("version")]
    public required string Version { get; init; }
}
