using System.Net.Http.Headers;
using System.Text.Json;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.SoftwareDeployment.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.SoftwareDeployment.Services;

public class PDQConnectService : IPDQConnectService
{
    private readonly HttpClient _httpClient;
    private readonly IConfigurationService _configurationService;
    private readonly ILogger<PDQConnectService> _logger;

    public PDQConnectService(
        HttpClient httpClient,
        IConfigurationService configurationService,
        ILogger<PDQConnectService> logger)
    {
        _httpClient = httpClient;
        _configurationService = configurationService;
        _logger = logger;

        ConfigureHttpClient();
    }

    private void ConfigureHttpClient()
    {
        var pdqConfig = _configurationService.PDQConnectConfig;
        var apiKey = pdqConfig.ApiKey;
        var apiUrl = pdqConfig.ApiUrl;

        _httpClient.BaseAddress = new Uri(apiUrl);
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
        _httpClient.Timeout = TimeSpan.FromSeconds(pdqConfig.RequestTimeoutSeconds);
    }

    /// <inheritdoc />
    public async Task DeployPackageAsync(string packageId, List<string> deviceIds)
    {
        try
        {
            var response = await _httpClient.PostAsync($"deployments?package={packageId}&targets={string.Join(",", deviceIds)}", null);
            response.EnsureSuccessStatusCode();

            _logger.LogInformation(
                "Package {PackageId} deployed to {DeviceCount} devices.",
                packageId,
                deviceIds.Count);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Failed to deploy package {PackageId} to PDQ Connect", packageId);
            throw new InvalidOperationException("PDQ deployment failed", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<PDQPackage>> SearchPackagesByNameAsync(string packageName)
    {
        try
        {
            var response = await _httpClient.GetAsync($"packages?filter[name]=~{Uri.EscapeDataString(packageName)}");
            response.EnsureSuccessStatusCode();

            var responseBody = await response.Content.ReadAsStringAsync();
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var doc = JsonDocument.Parse(responseBody);

            return doc.RootElement
                .GetProperty("data")
                .EnumerateArray()
                .Select(element => JsonSerializer.Deserialize<PDQPackage>(element.GetRawText(), options))
                .Where(package => package != null)
                .ToList()!;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Failed to list packages from PDQ Connect");
            throw new InvalidOperationException("Failed to list PDQ packages", ex);
        }
    }

    /// <inheritdoc />
    public async Task<PDQPackageWithVersions?> GetPackage(string packageId)
    {
        try
        {
            var response = await _httpClient.GetAsync($"packages/{packageId}");
            response.EnsureSuccessStatusCode();

            var responseBody = await response.Content.ReadAsStringAsync();
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var doc = JsonDocument.Parse(responseBody);

            var packageElement = doc.RootElement.GetProperty("data");

            return JsonSerializer.Deserialize<PDQPackageWithVersions>(packageElement.GetRawText(), options);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Failed to get package {PackageId} from PDQ Connect", packageId);
            throw new InvalidOperationException("Failed to get PDQ package", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<PDQDevice>> SearchDevicesAsync(string deviceName)
    {
        try
        {
            var response = await _httpClient.GetAsync($"devices?filter[name]=~{Uri.EscapeDataString(deviceName)}");
            response.EnsureSuccessStatusCode();

            var responseBody = await response.Content.ReadAsStringAsync();
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var doc = JsonDocument.Parse(responseBody);

            return doc.RootElement
                .GetProperty("data")
                .EnumerateArray()
                .Select(element => JsonSerializer.Deserialize<PDQDevice>(element.GetRawText(), options))
                .Where(device => device != null)
                .ToList()!;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Failed to search devices in PDQ Connect: {DeviceName}", deviceName);
            throw new InvalidOperationException("Failed to search PDQ devices", ex);
        }
    }

    /// <inheritdoc />
    public async Task<PDQDevice?> GetDevice(string deviceId)
    {
        try
        {
            var response = await _httpClient.GetAsync($"devices/{deviceId}");
            response.EnsureSuccessStatusCode();

            var responseBody = await response.Content.ReadAsStringAsync();
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var doc = JsonDocument.Parse(responseBody);

            var deviceElement = doc.RootElement.GetProperty("data");

            return JsonSerializer.Deserialize<PDQDevice>(deviceElement.GetRawText(), options);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Failed to search devices in PDQ Connect: {DeviceId}", deviceId);
            throw new InvalidOperationException("Failed to search PDQ devices", ex);
        }
    }
}
