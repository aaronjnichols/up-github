using System.Text.Json.Serialization;

namespace UnifiedPlatform.WebApi.Modules.SoftwareDeployment.ViewModels;

public class PDQPackage
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("latestPackageVersionId")]
    public required string LatestPackageVersionId { get; init; }

    [JsonPropertyName("latestVersion")]
    public required string LatestVersion { get; init; }

    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("publisher")]
    public required string Publisher { get; init; }

    [JsonPropertyName("source")]
    public required string Source { get; init; }
}
