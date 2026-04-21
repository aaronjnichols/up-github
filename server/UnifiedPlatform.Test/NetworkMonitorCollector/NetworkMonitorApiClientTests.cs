using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using UnifiedPlatform.NetworkMonitor.Collector.Configuration;
using UnifiedPlatform.NetworkMonitor.Collector.Services;
using UnifiedPlatform.ProjectLocator.Common.Contracts.V1;

namespace UnifiedPlatform.Test.NetworkMonitorCollector;

[TestClass]
public class NetworkMonitorApiClientTests
{
    [TestMethod]
    public async Task RegisterCollectorAsync_SendsBootstrapHeaderOnly()
    {
        HttpRequestMessage? capturedRequest = null;
        var handler = new DelegatingHandlerStub(async request =>
        {
            capturedRequest = request;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"collectorIdentifier":"test","serverUtc":1,"heartbeatIntervalSeconds":60,"offlineThresholdSeconds":300,"collectorToken":"test-token","collectorTokenIssuedUtc":1234567890}""",
                    Encoding.UTF8,
                    "application/json")
            };
        });

        var client = CreateClient(handler);

        await client.RegisterCollectorAsync(new CollectorRegistrationRequest
        {
            CollectorIdentifier = Guid.NewGuid().ToString("D"),
            DisplayName = "Collector",
            HostName = "collector-host",
            CollectorVersion = "1.0.0",
            HeartbeatIntervalSeconds = 60
        });

        Assert.IsNotNull(capturedRequest);
        Assert.AreEqual("bootstrap-key", capturedRequest.Headers.GetValues(NetworkMonitorHeaderNames.BootstrapKey).Single());
        Assert.IsFalse(capturedRequest.Headers.Contains(NetworkMonitorHeaderNames.CollectorToken));
        Assert.AreEqual("https://localhost:7188/network-monitor/collectors/agent/register", capturedRequest.RequestUri?.ToString());
    }

    [TestMethod]
    public async Task SendHeartbeatAsync_SendsCollectorTokenHeaderOnly()
    {
        HttpRequestMessage? capturedRequest = null;
        var handler = new DelegatingHandlerStub(async request =>
        {
            capturedRequest = request;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"collectorIdentifier":"test","serverUtc":1,"status":"Online","lastHeartbeatUtc":1,"heartbeatIntervalSeconds":60,"offlineThresholdSeconds":300}""",
                    Encoding.UTF8,
                    "application/json")
            };
        });

        var client = CreateClient(handler);
        var collectorToken = "collector-auth-token";

        await client.SendHeartbeatAsync(new CollectorHeartbeatRequest
        {
            CollectorIdentifier = Guid.NewGuid().ToString("D"),
            HeartbeatId = Guid.NewGuid(),
            CollectorHeartbeatUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            DisplayName = "Collector",
            HostName = "collector-host",
            CollectorVersion = "1.0.0",
            HeartbeatIntervalSeconds = 60
        }, collectorToken);

        Assert.IsNotNull(capturedRequest);
        Assert.AreEqual(collectorToken, capturedRequest.Headers.GetValues(NetworkMonitorHeaderNames.CollectorToken).Single());
        Assert.IsFalse(capturedRequest.Headers.Contains(NetworkMonitorHeaderNames.BootstrapKey));
        Assert.AreEqual("https://localhost:7188/network-monitor/collectors/agent/heartbeat", capturedRequest.RequestUri?.ToString());
    }

    [TestMethod]
    public async Task SendHeartbeatAsync_WhenUnauthorized_ThrowsWithStatusCode()
    {
        var handler = new DelegatingHandlerStub(async request =>
        {
            return new HttpResponseMessage(HttpStatusCode.Unauthorized);
        });

        var client = CreateClient(handler);

        var exception = await Assert.ThrowsExactlyAsync<HttpRequestException>(() => client.SendHeartbeatAsync(
            new CollectorHeartbeatRequest
            {
                CollectorIdentifier = Guid.NewGuid().ToString("D"),
                HeartbeatId = Guid.NewGuid(),
                CollectorHeartbeatUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                DisplayName = "Collector",
                HostName = "collector-host",
                CollectorVersion = "1.0.0",
                HeartbeatIntervalSeconds = 60
            },
            "invalid-token"));

        Assert.AreEqual(HttpStatusCode.Unauthorized, exception.StatusCode);
    }

    [TestMethod]
    public async Task SendHeartbeatAsync_WhenCollectorIsMissing_ThrowsWithStatusCode()
    {
        var handler = new DelegatingHandlerStub(async request =>
        {
            return new HttpResponseMessage(HttpStatusCode.NotFound)
            {
                Content = new StringContent("collector not found", Encoding.UTF8, "text/plain")
            };
        });

        var client = CreateClient(handler);

        var exception = await Assert.ThrowsExactlyAsync<HttpRequestException>(() => client.SendHeartbeatAsync(
            new CollectorHeartbeatRequest
            {
                CollectorIdentifier = Guid.NewGuid().ToString("D"),
                HeartbeatId = Guid.NewGuid(),
                CollectorHeartbeatUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                DisplayName = "Collector",
                HostName = "collector-host",
                CollectorVersion = "1.0.0",
                HeartbeatIntervalSeconds = 60
            },
            "stale-token"));

        Assert.AreEqual(HttpStatusCode.NotFound, exception.StatusCode);
    }

    private static NetworkMonitorApiClient CreateClient(HttpMessageHandler handler)
    {
        return new NetworkMonitorApiClient(
            new HttpClient(handler)
            {
                BaseAddress = new Uri("https://localhost:7188/")
            },
            Options.Create(new NetworkMonitorCollectorOptions
            {
                BootstrapKey = "bootstrap-key"
            }));
    }

    private sealed class DelegatingHandlerStub : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> _handler;

        public DelegatingHandlerStub(Func<HttpRequestMessage, Task<HttpResponseMessage>> handler)
        {
            _handler = handler;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return _handler(request);
        }
    }
}
