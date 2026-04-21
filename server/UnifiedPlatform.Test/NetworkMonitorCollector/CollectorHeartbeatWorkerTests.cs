using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using UnifiedPlatform.NetworkMonitor.Collector.Configuration;
using UnifiedPlatform.NetworkMonitor.Collector.Models;
using UnifiedPlatform.NetworkMonitor.Collector.Services;
using UnifiedPlatform.ProjectLocator.Common.Contracts.V1;

namespace UnifiedPlatform.Test.NetworkMonitorCollector;

[TestClass]
public class CollectorHeartbeatWorkerTests
{
    [TestMethod]
    public async Task ExecuteAsync_WhenHeartbeatReturnsNotFound_ReRegistersCollector()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        var localState = new CollectorLocalState
        {
            CollectorIdentifier = Guid.NewGuid().ToString("D"),
            CollectorToken = "stale-token",
            CollectorTokenIssuedUtc = 1
        };

        var collectorIdentityStore = new Mock<ICollectorIdentityStore>(MockBehavior.Strict);
        collectorIdentityStore
            .Setup(x => x.GetOrCreateStateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(localState);
        collectorIdentityStore
            .Setup(x => x.ClearCollectorTokenAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        collectorIdentityStore
            .Setup(x => x.SaveStateAsync(
                It.Is<CollectorLocalState>(state => state.CollectorToken == "fresh-token" && state.CollectorTokenIssuedUtc == 2),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var networkMonitorApiClient = new Mock<INetworkMonitorApiClient>(MockBehavior.Strict);
        networkMonitorApiClient
            .Setup(x => x.SendHeartbeatAsync(It.IsAny<CollectorHeartbeatRequest>(), "stale-token", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("collector missing", null, HttpStatusCode.NotFound));
        networkMonitorApiClient
            .Setup(x => x.RegisterCollectorAsync(
                It.Is<CollectorRegistrationRequest>(request => request.CollectorIdentifier == localState.CollectorIdentifier),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CollectorRegistrationResponse
            {
                CollectorIdentifier = localState.CollectorIdentifier,
                ServerUtc = 1,
                HeartbeatIntervalSeconds = 60,
                OfflineThresholdSeconds = 180,
                CollectorToken = "fresh-token",
                CollectorTokenIssuedUtc = 2
            });
        networkMonitorApiClient
            .Setup(x => x.SendHeartbeatAsync(It.IsAny<CollectorHeartbeatRequest>(), "fresh-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CollectorHeartbeatResponse
            {
                CollectorIdentifier = localState.CollectorIdentifier,
                ServerUtc = 3,
                Status = "Online",
                LastHeartbeatUtc = 3,
                HeartbeatIntervalSeconds = 60,
                OfflineThresholdSeconds = 300
            });

        var collectorMachineInfoProvider = new Mock<ICollectorMachineInfoProvider>(MockBehavior.Strict);
        collectorMachineInfoProvider.Setup(x => x.GetDisplayName()).Returns("Collector");
        collectorMachineInfoProvider.Setup(x => x.GetHostName()).Returns("collector-host");
        collectorMachineInfoProvider.Setup(x => x.GetCollectorVersion()).Returns("1.0.0");

        var collectorDelayStrategy = new Mock<ICollectorDelayStrategy>(MockBehavior.Strict);
        collectorDelayStrategy.Setup(x => x.GetHeartbeatDelay(60)).Returns(TimeSpan.Zero);
        collectorDelayStrategy
            .Setup(x => x.DelayAsync(TimeSpan.Zero, It.IsAny<CancellationToken>()))
            .Returns<TimeSpan, CancellationToken>((_, cancellationToken) =>
            {
                cancellationTokenSource.Cancel();
                return Task.FromCanceled(cancellationToken);
            });

        var optionsMonitor = new Mock<IOptionsMonitor<NetworkMonitorCollectorOptions>>(MockBehavior.Strict);
        optionsMonitor.SetupGet(x => x.CurrentValue).Returns(new NetworkMonitorCollectorOptions
        {
            HeartbeatIntervalSeconds = 60
        });

        var worker = new TestCollectorHeartbeatWorker(
            NullLogger<CollectorHeartbeatWorker>.Instance,
            collectorIdentityStore.Object,
            networkMonitorApiClient.Object,
            collectorMachineInfoProvider.Object,
            collectorDelayStrategy.Object,
            optionsMonitor.Object);

        await worker.RunAsync(cancellationTokenSource.Token);

        Assert.AreEqual("fresh-token", localState.CollectorToken);
        Assert.AreEqual(2L, localState.CollectorTokenIssuedUtc);
        collectorIdentityStore.Verify(x => x.ClearCollectorTokenAsync(It.IsAny<CancellationToken>()), Times.Once);
        collectorIdentityStore.Verify(x => x.SaveStateAsync(It.IsAny<CollectorLocalState>(), It.IsAny<CancellationToken>()), Times.Once);
        networkMonitorApiClient.Verify(x => x.RegisterCollectorAsync(It.IsAny<CollectorRegistrationRequest>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private sealed class TestCollectorHeartbeatWorker : CollectorHeartbeatWorker
    {
        public TestCollectorHeartbeatWorker(
            ILogger<CollectorHeartbeatWorker> logger,
            ICollectorIdentityStore collectorIdentityStore,
            INetworkMonitorApiClient networkMonitorApiClient,
            ICollectorMachineInfoProvider machineInfoProvider,
            ICollectorDelayStrategy collectorDelayStrategy,
            IOptionsMonitor<NetworkMonitorCollectorOptions> optionsMonitor)
            : base(
                logger,
                collectorIdentityStore,
                networkMonitorApiClient,
                machineInfoProvider,
                collectorDelayStrategy,
                optionsMonitor)
        {
        }

        public Task RunAsync(CancellationToken cancellationToken)
        {
            return ExecuteAsync(cancellationToken);
        }
    }
}
