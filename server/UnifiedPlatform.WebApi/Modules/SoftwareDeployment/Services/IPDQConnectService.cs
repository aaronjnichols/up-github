using UnifiedPlatform.WebApi.Modules.SoftwareDeployment.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.SoftwareDeployment.Services;

public interface IPDQConnectService
{
    /// <summary>
    /// Deploy a package to specified devices
    /// </summary>
    /// <param name="packageId">PDQ Package ID</param>
    /// <param name="deviceIds">List of PDQ Device or Group IDs to deploy to</param>
    Task DeployPackageAsync(string packageId, List<string> deviceIds);

    /// <summary>
    /// Search for packages in PDQ by name
    /// </summary>
    /// <param name="packageName">The name of the package to search for.</param>
    /// <returns>A list of matching PDQ packages.</returns>
    Task<List<PDQPackage>> SearchPackagesByNameAsync(string packageName);

    /// <summary>
    /// Search for devices in PDQ
    /// </summary>
    /// <param name="deviceName">Device name to search for</param>
    /// <returns>List of matching devices</returns>
    Task<List<PDQDevice>> SearchDevicesAsync(string deviceName);

    /// <summary>
    /// Retrieves a package and its available versions by the specified package identifier.
    /// </summary>
    /// <param name="packageId">The unique identifier of the package to retrieve. Cannot be null or empty.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains a <see
    /// cref="PDQPackageWithVersions"/> object with package details and versions if found; otherwise, <see
    /// langword="null"/>.</returns>
    Task<PDQPackageWithVersions?> GetPackage(string packageId);

    /// <summary>
    /// Retrieves the device information for the specified device identifier asynchronously.
    /// </summary>
    /// <param name="deviceId">The unique identifier of the device to retrieve. Cannot be null or empty.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the <see cref="PDQDevice"/>
    /// associated with the specified device identifier, or <c>null</c> if no matching device is found.</returns>
    Task<PDQDevice?> GetDevice(string deviceId);
}
