using UnifiedPlatform.WebApi.Modules.Observatory.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Observatory.Services;

public interface IObservatoryActivityRepository
{
    Task FinalizeTimedOutSessionsAsync(long now, long sessionTimeoutMs);

    Task EndSessionsForOtherModulesAsync(string username, string moduleCode);

    Task<int> TryUpdateActiveSessionAsync(
        string username,
        string moduleCode,
        string route,
        int interactionIncrement,
        long now);

    Task InsertSessionAsync(ObservatoryActivityLogViewModel session);

    Task<IReadOnlyList<ObservatoryActivityLogViewModel>> GetLogsAsync(bool historicalOnly, int limit);
}
