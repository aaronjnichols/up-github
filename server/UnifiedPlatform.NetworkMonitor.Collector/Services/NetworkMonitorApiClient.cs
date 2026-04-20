using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using UnifiedPlatform.NetworkMonitor.Collector.Configuration;
using UnifiedPlatform.ProjectLocator.Common.Contracts.V1;

namespace UnifiedPlatform.NetworkMonitor.Collector.Services;

public class NetworkMonitorApiClient : INetworkMonitorApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _httpClient;
    private readonly IOptions<NetworkMonitorCollectorOptions> _options;

    public NetworkMonitorApiClient(
        HttpClient httpClient,
        IOptions<NetworkMonitorCollectorOptions> options)
    {
        _httpClient = httpClient;
        _options = options;
    }

    public Task<CollectorRegistrationResponse> RegisterCollectorAsync(
        CollectorRegistrationRequest request,
        CancellationToken cancellationToken = default)
    {
        return PostAsync<CollectorRegistrationRequest, CollectorRegistrationResponse>(
            "network-monitor/collectors/agent/register",
            request,
            useBootstrapKey: true,
            collectorToken: null,
            cancellationToken);
    }

    public Task<CollectorHeartbeatResponse> SendHeartbeatAsync(
        CollectorHeartbeatRequest request,
        string collectorToken,
        CancellationToken cancellationToken = default)
    {
        return PostAsync<CollectorHeartbeatRequest, CollectorHeartbeatResponse>(
            "network-monitor/collectors/agent/heartbeat",
            request,
            useBootstrapKey: false,
            collectorToken,
            cancellationToken);
    }

    private async Task<TResponse> PostAsync<TRequest, TResponse>(
        string requestUri,
        TRequest request,
        bool useBootstrapKey,
        string? collectorToken,
        CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, requestUri)
        {
            Content = JsonContent.Create(request, options: JsonOptions)
        };

        if (useBootstrapKey)
        {
            message.Headers.Add(NetworkMonitorHeaderNames.BootstrapKey, _options.Value.BootstrapKey);
        }
        else if (!string.IsNullOrEmpty(collectorToken))
        {
            message.Headers.Add(NetworkMonitorHeaderNames.CollectorToken, collectorToken);
        }

        using var response = await _httpClient.SendAsync(message, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException(
                $"Network Monitor request to '{requestUri}' failed with status {(int)response.StatusCode}. Response: {responseBody}",
                null,
                response.StatusCode);
        }

        var payload = await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions, cancellationToken);
        return payload ?? throw new InvalidOperationException($"Network Monitor response for '{requestUri}' was empty.");
    }
}
