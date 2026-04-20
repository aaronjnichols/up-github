using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.NetworkMonitorSchema;
using UnifiedPlatform.ProjectLocator.Common.Contracts.V1;
using UnifiedPlatform.WebApi.Modules.NetworkMonitor.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.NetworkMonitor.Services;

public class NetworkMonitorCollectorService : INetworkMonitorCollectorService
{
    private const string StatusOnline = "Online";
    private const string StatusOffline = "Offline";
    private const string StatusUnknown = "Unknown";
    private const string UnauthorizedError = "Unauthorized: invalid or missing collector token";
    private readonly UnifiedPlatformDataContext _dbContext;
    private readonly IConfigurationService _configurationService;
    private readonly ICollectorTokenService _tokenService;

    public NetworkMonitorCollectorService(
        UnifiedPlatformDataContext dbContext,
        IConfigurationService configurationService,
        ICollectorTokenService tokenService)
    {
        _dbContext = dbContext;
        _configurationService = configurationService;
        _tokenService = tokenService;
    }

    public async Task<IReadOnlyList<CollectorStatusViewModel>> GetCollectorsAsync(CancellationToken cancellationToken = default)
    {
        var collectors = await _dbContext.NetworkMonitorCollectors
            .AsNoTracking()
            .Where(x => !x.IsDeleted)
            .OrderBy(x => x.DisplayName)
            .ThenBy(x => x.CollectorIdentifier)
            .ToListAsync(cancellationToken);

        var nowUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        return collectors.Select(x => CreateStatusViewModel(x, nowUtc)).ToList();
    }

    public async Task<CollectorStatusViewModel?> GetCollectorAsync(string collectorIdentifier, CancellationToken cancellationToken = default)
    {
        var normalizedCollectorIdentifier = NormalizeCollectorIdentifier(collectorIdentifier);
        var collector = await _dbContext.NetworkMonitorCollectors
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => !x.IsDeleted && x.CollectorIdentifier == normalizedCollectorIdentifier,
                cancellationToken);

        return collector is null
            ? null
            : CreateStatusViewModel(collector, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
    }

    public async Task<CollectorRegistrationResponse> RegisterCollectorAgentAsync(
        CollectorRegistrationRequest request,
        string? remoteAddress,
        CancellationToken cancellationToken = default)
    {
        ValidateRegistrationRequest(request);

        var collectorIdentifier = NormalizeCollectorIdentifier(request.CollectorIdentifier);
        var serverNowUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var collector = await _dbContext.NetworkMonitorCollectors
            .FirstOrDefaultAsync(
                x => !x.IsDeleted && x.CollectorIdentifier == collectorIdentifier,
                cancellationToken);

        if (collector is null)
        {
            collector = new NetworkMonitorCollector
            {
                CollectorIdentifier = collectorIdentifier,
                DisplayName = request.DisplayName.Trim(),
                HostName = request.HostName.Trim(),
                HeartbeatIntervalSeconds = request.HeartbeatIntervalSeconds,
                OfflineThresholdSeconds = GetDefaultOfflineThresholdSeconds(),
                CreatedUtc = serverNowUtc,
                CreatedBy = collectorIdentifier,
                ModifiedUtc = serverNowUtc,
                ModifiedBy = collectorIdentifier
            };

            _dbContext.NetworkMonitorCollectors.Add(collector);
        }
        else
        {
            collector.DisplayName = request.DisplayName.Trim();
            collector.HostName = request.HostName.Trim();
            collector.HeartbeatIntervalSeconds = request.HeartbeatIntervalSeconds;
            collector.OfflineThresholdSeconds = GetDefaultOfflineThresholdSeconds();
            collector.ModifiedUtc = serverNowUtc;
            collector.ModifiedBy = collectorIdentifier;
        }

        collector.LastRegistrationUtc = serverNowUtc;
        collector.LastRegistrationAddress = NormalizeOptionalValue(remoteAddress, 45);
        collector.LastRegistrationVersion = NormalizeOptionalValue(request.CollectorVersion, 50);

        var collectorToken = _tokenService.GenerateCollectorToken();
        var tokenHash = _tokenService.HashCollectorToken(collectorToken);
        collector.CollectorAuthTokenHash = tokenHash;
        collector.CollectorAuthTokenIssuedUtc = serverNowUtc;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new CollectorRegistrationResponse
        {
            CollectorIdentifier = collector.CollectorIdentifier,
            ServerUtc = serverNowUtc,
            HeartbeatIntervalSeconds = GetDefaultHeartbeatIntervalSeconds(),
            OfflineThresholdSeconds = collector.OfflineThresholdSeconds,
            CollectorToken = collectorToken,
            CollectorTokenIssuedUtc = serverNowUtc
        };
    }

    public async Task<CollectorHeartbeatResponse?> RecordHeartbeatAsync(
        CollectorHeartbeatRequest request,
        string? collectorToken,
        string? remoteAddress,
        CancellationToken cancellationToken = default)
    {
        ValidateHeartbeatRequest(request);

        if (string.IsNullOrEmpty(collectorToken))
        {
            throw new UnauthorizedAccessException(UnauthorizedError);
        }

        var collectorIdentifier = NormalizeCollectorIdentifier(request.CollectorIdentifier);
        var collector = await _dbContext.NetworkMonitorCollectors
            .FirstOrDefaultAsync(
                x => !x.IsDeleted && x.CollectorIdentifier == collectorIdentifier,
                cancellationToken);

        if (collector is null)
        {
            return null;
        }

        if (!_tokenService.ValidateCollectorToken(collectorToken, collector.CollectorAuthTokenHash))
        {
            throw new UnauthorizedAccessException(UnauthorizedError);
        }

        var duplicateExists = await _dbContext.NetworkMonitorCollectorHeartbeats
            .AsNoTracking()
            .AnyAsync(
                x => x.CollectorId == collector.Id && x.HeartbeatId == request.HeartbeatId,
                cancellationToken);

        var serverNowUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        if (!duplicateExists)
        {
            collector.DisplayName = request.DisplayName.Trim();
            collector.HostName = request.HostName.Trim();
            collector.LastHeartbeatUtc = serverNowUtc;
            collector.LastHeartbeatAddress = NormalizeOptionalValue(remoteAddress, 45);
            collector.LastHeartbeatVersion = NormalizeOptionalValue(request.CollectorVersion, 50);
            collector.HeartbeatIntervalSeconds = request.HeartbeatIntervalSeconds;
            collector.OfflineThresholdSeconds = GetDefaultOfflineThresholdSeconds();
            collector.ModifiedUtc = serverNowUtc;
            collector.ModifiedBy = collectorIdentifier;

            _dbContext.NetworkMonitorCollectorHeartbeats.Add(new NetworkMonitorCollectorHeartbeat
            {
                CollectorId = collector.Id,
                HeartbeatId = request.HeartbeatId,
                CollectorHeartbeatUtc = request.CollectorHeartbeatUtc,
                ReceivedUtc = serverNowUtc,
                RemoteAddress = NormalizeOptionalValue(remoteAddress, 45),
                CollectorVersion = NormalizeOptionalValue(request.CollectorVersion, 50),
                HeartbeatIntervalSeconds = request.HeartbeatIntervalSeconds,
                CreatedUtc = serverNowUtc,
                CreatedBy = collector.CollectorIdentifier
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return new CollectorHeartbeatResponse
        {
            CollectorIdentifier = collector.CollectorIdentifier,
            ServerUtc = serverNowUtc,
            Status = GetCollectorStatus(collector, serverNowUtc),
            LastHeartbeatUtc = collector.LastHeartbeatUtc,
            HeartbeatIntervalSeconds = GetDefaultHeartbeatIntervalSeconds(),
            OfflineThresholdSeconds = collector.OfflineThresholdSeconds
        };
    }

    private CollectorStatusViewModel CreateStatusViewModel(NetworkMonitorCollector collector, long nowUtc)
    {
        return new CollectorStatusViewModel
        {
            CollectorIdentifier = collector.CollectorIdentifier,
            DisplayName = collector.DisplayName,
            HostName = collector.HostName,
            Status = GetCollectorStatus(collector, nowUtc),
            LastRegistrationUtc = collector.LastRegistrationUtc,
            LastRegistrationAddress = collector.LastRegistrationAddress,
            LastRegistrationVersion = collector.LastRegistrationVersion,
            LastHeartbeatUtc = collector.LastHeartbeatUtc,
            LastHeartbeatAddress = collector.LastHeartbeatAddress,
            LastHeartbeatVersion = collector.LastHeartbeatVersion,
            HeartbeatIntervalSeconds = collector.HeartbeatIntervalSeconds,
            OfflineThresholdSeconds = collector.OfflineThresholdSeconds
        };
    }

    private static void ValidateRegistrationRequest(CollectorRegistrationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        NormalizeCollectorIdentifier(request.CollectorIdentifier);
        NormalizeRequiredValue(request.DisplayName, nameof(request.DisplayName));
        NormalizeRequiredValue(request.HostName, nameof(request.HostName));
        NormalizeRequiredValue(request.CollectorVersion, nameof(request.CollectorVersion));
        ValidateHeartbeatIntervalSeconds(request.HeartbeatIntervalSeconds);
    }

    private static void ValidateHeartbeatRequest(CollectorHeartbeatRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        NormalizeCollectorIdentifier(request.CollectorIdentifier);
        NormalizeRequiredValue(request.DisplayName, nameof(request.DisplayName));
        NormalizeRequiredValue(request.HostName, nameof(request.HostName));
        NormalizeRequiredValue(request.CollectorVersion, nameof(request.CollectorVersion));
        if (request.HeartbeatId == Guid.Empty)
        {
            throw new ArgumentException("HeartbeatId is required.", nameof(request.HeartbeatId));
        }

        if (request.CollectorHeartbeatUtc <= 0)
        {
            throw new ArgumentException("CollectorHeartbeatUtc must be greater than zero.", nameof(request.CollectorHeartbeatUtc));
        }

        ValidateHeartbeatIntervalSeconds(request.HeartbeatIntervalSeconds);
    }

    private string GetCollectorStatus(NetworkMonitorCollector collector, long nowUtc)
    {
        if (collector.LastHeartbeatUtc is null)
        {
            return StatusUnknown;
        }

        var offlineThresholdMilliseconds = (long)collector.OfflineThresholdSeconds * 1000;
        return nowUtc - collector.LastHeartbeatUtc.Value <= offlineThresholdMilliseconds
            ? StatusOnline
            : StatusOffline;
    }

    private int GetDefaultHeartbeatIntervalSeconds()
    {
        return Math.Max(1, _configurationService.NetworkMonitorConfig.DefaultHeartbeatIntervalSeconds);
    }

    private int GetDefaultOfflineThresholdSeconds()
    {
        return Math.Max(1, _configurationService.NetworkMonitorConfig.DefaultOfflineThresholdSeconds);
    }

    private static void ValidateHeartbeatIntervalSeconds(int heartbeatIntervalSeconds)
    {
        if (heartbeatIntervalSeconds <= 0)
        {
            throw new ArgumentException("HeartbeatIntervalSeconds must be greater than zero.", nameof(heartbeatIntervalSeconds));
        }
    }

    private static string NormalizeCollectorIdentifier(string collectorIdentifier)
    {
        var normalizedValue = NormalizeRequiredValue(collectorIdentifier, nameof(collectorIdentifier));
        if (!Guid.TryParse(normalizedValue, out var parsedGuid))
        {
            throw new ArgumentException("CollectorIdentifier must be a GUID.", nameof(collectorIdentifier));
        }

        return parsedGuid.ToString("D");
    }

    private static string NormalizeRequiredValue(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A value is required.", parameterName);
        }

        return value.Trim();
    }

    private static string? NormalizeOptionalValue(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmedValue = value.Trim();
        return trimmedValue.Length <= maxLength ? trimmedValue : trimmedValue[..maxLength];
    }
}
