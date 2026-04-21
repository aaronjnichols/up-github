using Microsoft.EntityFrameworkCore;
using Moq;
using UnifiedPlatform.Common.Configuration;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.ProjectLocator.Common.Contracts.V1;
using UnifiedPlatform.WebApi.Modules.NetworkMonitor.Services;
using UnifiedPlatformCollectorModel = UnifiedPlatform.Models.NetworkMonitorSchema.NetworkMonitorCollector;

namespace UnifiedPlatform.Test.WebApi.NetworkMonitor.Services;

[TestClass]
public class NetworkMonitorCollectorServiceTests
{
    [TestMethod]
    public async Task RegisterCollectorAgentAsync_WhenCollectorIsNew_CreatesCollector()
    {
        await using var dbContext = CreateDbContext();
        var (service, tokenService) = CreateService(dbContext);
        var collectorIdentifier = Guid.NewGuid().ToString("D");

        var result = await service.RegisterCollectorAgentAsync(
            new CollectorRegistrationRequest
            {
                CollectorIdentifier = collectorIdentifier,
                DisplayName = "Collector A",
                HostName = "collector-a",
                CollectorVersion = "1.0.0",
                HeartbeatIntervalSeconds = 45
            },
            "10.0.0.10");

        var collector = await dbContext.NetworkMonitorCollectors.SingleAsync();

        Assert.AreEqual(collectorIdentifier, result.CollectorIdentifier);
        Assert.AreEqual("Collector A", collector.DisplayName);
        Assert.AreEqual("collector-a", collector.HostName);
        Assert.AreEqual("10.0.0.10", collector.LastRegistrationAddress);
        Assert.AreEqual("1.0.0", collector.LastRegistrationVersion);
        Assert.AreEqual(45, collector.HeartbeatIntervalSeconds);
        Assert.AreEqual(300, collector.OfflineThresholdSeconds);
        Assert.IsNotNull(result.CollectorToken);
        Assert.IsTrue(result.CollectorTokenIssuedUtc > 0);
        Assert.IsNotNull(collector.CollectorAuthTokenHash);
    }

    [TestMethod]
    public async Task RegisterCollectorAgentAsync_WhenCollectorExists_UpdatesCollector()
    {
        await using var dbContext = CreateDbContext();
        dbContext.NetworkMonitorCollectors.Add(new UnifiedPlatformCollectorModel
        {
            CollectorIdentifier = Guid.NewGuid().ToString("D"),
            DisplayName = "Old Name",
            HostName = "old-host",
            HeartbeatIntervalSeconds = 30,
            OfflineThresholdSeconds = 300
        });
        await dbContext.SaveChangesAsync();

        var collector = await dbContext.NetworkMonitorCollectors.SingleAsync();
        var (service, tokenService) = CreateService(dbContext);
        var originalHash = collector.CollectorAuthTokenHash;

        var result = await service.RegisterCollectorAgentAsync(
            new CollectorRegistrationRequest
            {
                CollectorIdentifier = collector.CollectorIdentifier,
                DisplayName = "New Name",
                HostName = "new-host",
                CollectorVersion = "2.0.0",
                HeartbeatIntervalSeconds = 60
            },
            "127.0.0.1");

        Assert.AreEqual("New Name", collector.DisplayName);
        Assert.AreEqual("new-host", collector.HostName);
        Assert.AreEqual("2.0.0", collector.LastRegistrationVersion);
        Assert.AreEqual(60, collector.HeartbeatIntervalSeconds);
        Assert.IsNotNull(result.CollectorToken);
        Assert.AreNotEqual(originalHash, collector.CollectorAuthTokenHash);
    }

    [TestMethod]
    public async Task RegisterCollectorAgentAsync_WhenCollectorIdentifierIsInvalid_Throws()
    {
        await using var dbContext = CreateDbContext();
        var (service, tokenService) = CreateService(dbContext);

        await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.RegisterCollectorAgentAsync(
            new CollectorRegistrationRequest
            {
                CollectorIdentifier = "collector-01",
                DisplayName = "Collector",
                HostName = "collector",
                CollectorVersion = "1.0.0",
                HeartbeatIntervalSeconds = 30
            },
            "127.0.0.1"));
    }

    [TestMethod]
    public async Task RecordHeartbeatAsync_WhenHeartbeatIsNew_InsertsHeartbeatAndUpdatesCollector()
    {
        await using var dbContext = CreateDbContext();
        var (collectorIdentifier, token) = await SeedCollectorWithTokenAsync(dbContext);
        var (service, tokenService) = CreateService(dbContext);
        var heartbeatId = Guid.NewGuid();

        var result = await service.RecordHeartbeatAsync(
            new CollectorHeartbeatRequest
            {
                CollectorIdentifier = collectorIdentifier,
                HeartbeatId = heartbeatId,
                CollectorHeartbeatUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                DisplayName = "Collector Runtime",
                HostName = "runtime-host",
                CollectorVersion = "1.0.1",
                HeartbeatIntervalSeconds = 50
            },
            token,
            "10.1.2.3");

        var collector = await dbContext.NetworkMonitorCollectors.SingleAsync();
        var heartbeat = await dbContext.NetworkMonitorCollectorHeartbeats.SingleAsync();

        Assert.IsNotNull(result);
        Assert.AreEqual("Online", result.Status);
        Assert.AreEqual(heartbeatId, heartbeat.HeartbeatId);
        Assert.AreEqual(collector.Id, heartbeat.CollectorId);
        Assert.AreEqual("runtime-host", collector.HostName);
        Assert.AreEqual("10.1.2.3", collector.LastHeartbeatAddress);
        Assert.AreEqual("1.0.1", collector.LastHeartbeatVersion);
    }

    [TestMethod]
    public async Task RecordHeartbeatAsync_WhenHeartbeatIsDuplicate_DoesNotInsertSecondRow()
    {
        await using var dbContext = CreateDbContext();
        var (collectorIdentifier, token) = await SeedCollectorWithTokenAsync(dbContext);
        var (service, tokenService) = CreateService(dbContext);
        var heartbeatId = Guid.NewGuid();
        var request = new CollectorHeartbeatRequest
        {
            CollectorIdentifier = collectorIdentifier,
            HeartbeatId = heartbeatId,
            CollectorHeartbeatUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            DisplayName = "Collector Runtime",
            HostName = "runtime-host",
            CollectorVersion = "1.0.1",
            HeartbeatIntervalSeconds = 50
        };

        await service.RecordHeartbeatAsync(request, token, "10.1.2.3");
        await service.RecordHeartbeatAsync(request, token, "10.1.2.3");

        Assert.AreEqual(1, await dbContext.NetworkMonitorCollectorHeartbeats.CountAsync());
    }

    [TestMethod]
    public async Task RecordHeartbeatAsync_WhenCollectorDoesNotExist_ReturnsNull()
    {
        await using var dbContext = CreateDbContext();
        var (service, tokenService) = CreateService(dbContext);

        var result = await service.RecordHeartbeatAsync(
            new CollectorHeartbeatRequest
            {
                CollectorIdentifier = Guid.NewGuid().ToString("D"),
                HeartbeatId = Guid.NewGuid(),
                CollectorHeartbeatUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                DisplayName = "Collector Runtime",
                HostName = "runtime-host",
                CollectorVersion = "1.0.1",
                HeartbeatIntervalSeconds = 50
            },
            "valid-token",
            "10.1.2.3");

        Assert.IsNull(result);
    }

    [TestMethod]
    public async Task RecordHeartbeatAsync_WhenTokenIsMissing_ThrowsUnauthorized()
    {
        await using var dbContext = CreateDbContext();
        var collectorIdentifier = await SeedCollectorAsync(dbContext);
        var (service, tokenService) = CreateService(dbContext);

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => service.RecordHeartbeatAsync(
            new CollectorHeartbeatRequest
            {
                CollectorIdentifier = collectorIdentifier,
                HeartbeatId = Guid.NewGuid(),
                CollectorHeartbeatUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                DisplayName = "Collector",
                HostName = "collector",
                CollectorVersion = "1.0.0",
                HeartbeatIntervalSeconds = 60
            },
            null,
            "127.0.0.1"));
    }

    [TestMethod]
    public async Task RecordHeartbeatAsync_WhenTokenIsInvalid_ThrowsUnauthorized()
    {
        await using var dbContext = CreateDbContext();
        var collectorIdentifier = await SeedCollectorAsync(dbContext);
        var (service, tokenService) = CreateService(dbContext);

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => service.RecordHeartbeatAsync(
            new CollectorHeartbeatRequest
            {
                CollectorIdentifier = collectorIdentifier,
                HeartbeatId = Guid.NewGuid(),
                CollectorHeartbeatUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                DisplayName = "Collector",
                HostName = "collector",
                CollectorVersion = "1.0.0",
                HeartbeatIntervalSeconds = 60
            },
            "invalid-token",
            "127.0.0.1"));
    }

    [TestMethod]
    public async Task GetCollectorsAsync_ComputesPresenceStatuses()
    {
        await using var dbContext = CreateDbContext();
        var nowUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        dbContext.NetworkMonitorCollectors.AddRange(
            new UnifiedPlatformCollectorModel
            {
                CollectorIdentifier = Guid.NewGuid().ToString("D"),
                DisplayName = "Unknown",
                HostName = "unknown",
                HeartbeatIntervalSeconds = 60,
                OfflineThresholdSeconds = 300
            },
            new UnifiedPlatformCollectorModel
            {
                CollectorIdentifier = Guid.NewGuid().ToString("D"),
                DisplayName = "Online",
                HostName = "online",
                LastHeartbeatUtc = nowUtc - 10_000,
                HeartbeatIntervalSeconds = 60,
                OfflineThresholdSeconds = 300
            },
            new UnifiedPlatformCollectorModel
            {
                CollectorIdentifier = Guid.NewGuid().ToString("D"),
                DisplayName = "Offline",
                HostName = "offline",
                LastHeartbeatUtc = nowUtc - 400_000,
                HeartbeatIntervalSeconds = 60,
                OfflineThresholdSeconds = 300
            });
        await dbContext.SaveChangesAsync();
        var (service, tokenService) = CreateService(dbContext);

        var results = await service.GetCollectorsAsync();

        CollectionAssert.AreEquivalent(
            new[] { "Unknown", "Online", "Offline" },
            results.Select(x => x.Status).ToArray());
    }

    private static async Task<string> SeedCollectorAsync(UnifiedPlatformDataContext dbContext)
    {
        var collectorIdentifier = Guid.NewGuid().ToString("D");
        dbContext.NetworkMonitorCollectors.Add(new UnifiedPlatformCollectorModel
        {
            CollectorIdentifier = collectorIdentifier,
            DisplayName = "Collector",
            HostName = "collector",
            HeartbeatIntervalSeconds = 60,
            OfflineThresholdSeconds = 300
        });
        await dbContext.SaveChangesAsync();
        return collectorIdentifier;
    }

    private static async Task<(string collectorIdentifier, string token)> SeedCollectorWithTokenAsync(UnifiedPlatformDataContext dbContext)
    {
        var tokenService = new CollectorTokenService();
        var token = tokenService.GenerateCollectorToken();
        var tokenHash = tokenService.HashCollectorToken(token);

        var collectorIdentifier = Guid.NewGuid().ToString("D");
        dbContext.NetworkMonitorCollectors.Add(new UnifiedPlatformCollectorModel
        {
            CollectorIdentifier = collectorIdentifier,
            DisplayName = "Collector",
            HostName = "collector",
            HeartbeatIntervalSeconds = 60,
            OfflineThresholdSeconds = 300,
            CollectorAuthTokenHash = tokenHash,
            CollectorAuthTokenIssuedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        });
        await dbContext.SaveChangesAsync();
        return (collectorIdentifier, token);
    }

    private static (NetworkMonitorCollectorService service, ICollectorTokenService tokenService) CreateService(UnifiedPlatformDataContext dbContext)
    {
        var configurationService = new Mock<IConfigurationService>();
        configurationService.SetupGet(x => x.NetworkMonitorConfig).Returns(new NetworkMonitorConfig
        {
            CollectorBootstrapKey = "bootstrap-key",
            DefaultHeartbeatIntervalSeconds = 60,
            DefaultOfflineThresholdSeconds = 300,
            CollectorEndpointsEnabled = true
        });

        var tokenService = new CollectorTokenService();
        var service = new NetworkMonitorCollectorService(dbContext, configurationService.Object, tokenService);
        return (service, tokenService);
    }

    private static UnifiedPlatformDataContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new UnifiedPlatformDataContext(options);
    }
}
