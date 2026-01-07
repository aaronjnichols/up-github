using System.Text.Json.Serialization;

namespace UnifiedPlatform.WebApi.Modules.SoftwareDeployment.ViewModels;

public class PDQPackageWithVersions : PDQPackage
{
    [JsonPropertyName("packageVersions")]
    public List<PDQPackageVersion> PackageVersions { get; init; } = new List<PDQPackageVersion>();
}
