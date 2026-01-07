using UnifiedPlatform.WebApi.Modules.SoftwareDeployment.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.SoftwareDeployment.Services;

public interface ISoftwareDeploymentService
{
    /// <summary>
    /// Deploy a package to a computer
    /// </summary>
    Task<Deployment> DeployPackageAsync(DeployRequest request);

    /// <summary>
    /// Get deployment history since a specific date
    /// </summary>
    /// <param name="since">The start date to filter deployment history</param>
    Task<List<Deployment>> GetDeploymentHistoryAsync(DateTimeOffset since);
}
