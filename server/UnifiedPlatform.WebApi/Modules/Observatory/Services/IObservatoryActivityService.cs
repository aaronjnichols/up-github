using UnifiedPlatform.WebApi.Modules.Observatory.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Observatory.Services;

public interface IObservatoryActivityService
{
    Task TrackRequestAsync(string username, string route, string httpMethod);
    Task<IReadOnlyList<ObservatoryActivityLogViewModel>> GetLogsAsync(bool historicalOnly);
}
