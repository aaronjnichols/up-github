using UnifiedPlatform.WebApi.Modules.Observatory.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Observatory.Services;

public class ObservatoryActivityService : IObservatoryActivityService
{
    private static readonly HashSet<string> InteractionMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Post,
        HttpMethods.Put,
        HttpMethods.Patch,
        HttpMethods.Delete,
    };

    private static readonly HashSet<string> ExcludedModuleCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "CurrentUser",
        "Logging",
    };
    private static readonly HashSet<string> ExcludedRoutePrefixes = new(StringComparer.OrdinalIgnoreCase)
    {
        "/notifications/inapp",
    };

    private sealed record TrackedModule(string ModuleCode, string RootPath);

    private const int DefaultResultLimit = 500;

    private readonly IObservatoryActivityRepository _observatoryActivityRepository;
    private readonly List<TrackedModule> _trackedModules;
    private readonly long _sessionTimeoutMs;

    public ObservatoryActivityService(
        IModuleRegistry moduleRegistry,
        IObservatoryActivityRepository observatoryActivityRepository,
        TimeSpan? sessionTimeout = null)
    {
        _sessionTimeoutMs = (long)(sessionTimeout ?? TimeSpan.FromMinutes(15)).TotalMilliseconds;
        _observatoryActivityRepository = observatoryActivityRepository;
        _trackedModules = moduleRegistry.GetAllModules()
            .Where(x => !ExcludedModuleCodes.Contains(x.ModuleCode))
            .Select(x => new TrackedModule(
                x.ModuleCode,
                NormalizePath(x.RootPath)))
            .OrderByDescending(x => x.RootPath.Length)
            .ToList();
    }

    public async Task TrackRequestAsync(string username, string route, string httpMethod)
    {
        if (string.IsNullOrWhiteSpace(route))
        {
            return;
        }

        var normalizedRoute = NormalizePath(route);
        if (IsExcludedRoute(normalizedRoute))
        {
            return;
        }

        var trackedModule = ResolveTrackedModule(route);
        if (trackedModule is null)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var normalizedUser = string.IsNullOrWhiteSpace(username) ? "Unauthenticated user" : username;
        var normalizedMethod = string.IsNullOrWhiteSpace(httpMethod) ? HttpMethods.Get : httpMethod.ToUpperInvariant();
        var interactionIncrement = InteractionMethods.Contains(normalizedMethod) ? 1 : 0;
        await _observatoryActivityRepository.FinalizeTimedOutSessionsAsync(now, _sessionTimeoutMs);
        await _observatoryActivityRepository.EndSessionsForOtherModulesAsync(normalizedUser, trackedModule.ModuleCode);

        var rowsAffected = await _observatoryActivityRepository.TryUpdateActiveSessionAsync(
            normalizedUser,
            trackedModule.ModuleCode,
            normalizedRoute,
            interactionIncrement,
            now);

        if (rowsAffected > 0)
        {
            return;
        }

        await _observatoryActivityRepository.InsertSessionAsync(
            new ObservatoryActivityLogViewModel
            {
                Id = string.Empty,
                Username = normalizedUser,
                ModuleCode = trackedModule.ModuleCode,
                Route = normalizedRoute,
                Started = now,
                LastSeen = now,
                Ended = null,
                EndReason = null,
                InteractionCount = interactionIncrement,
            });
    }

    public async Task<IReadOnlyList<ObservatoryActivityLogViewModel>> GetLogsAsync(bool historicalOnly)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        await _observatoryActivityRepository.FinalizeTimedOutSessionsAsync(now, _sessionTimeoutMs);
        return await _observatoryActivityRepository.GetLogsAsync(historicalOnly, DefaultResultLimit);
    }

    private static bool IsExcludedRoute(string normalizedRoute)
    {
        foreach (var excludedPrefix in ExcludedRoutePrefixes)
        {
            if (normalizedRoute.Equals(excludedPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (normalizedRoute.StartsWith($"{excludedPrefix}/", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private TrackedModule? ResolveTrackedModule(string route)
    {
        var normalizedRoute = NormalizePath(route);

        foreach (var trackedModule in _trackedModules)
        {
            if (normalizedRoute.Equals(trackedModule.RootPath, StringComparison.OrdinalIgnoreCase))
            {
                return trackedModule;
            }

            if (normalizedRoute.StartsWith($"{trackedModule.RootPath}/", StringComparison.OrdinalIgnoreCase))
            {
                return trackedModule;
            }
        }

        return null;
    }

    private static string NormalizePath(string path)
    {
        var normalized = path.Trim();

        if (!normalized.StartsWith('/'))
        {
            normalized = $"/{normalized}";
        }

        normalized = normalized.TrimEnd('/');

        if (string.IsNullOrWhiteSpace(normalized))
        {
            return "/";
        }

        return normalized.ToLowerInvariant();
    }
}
