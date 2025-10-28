using UnifiedPlatform.WebApi.Logging.ViewModels;

namespace UnifiedPlatform.WebApi.Logging.Services
{
    public interface ILoggingService
    {
        Task Log(ClientLogViewModel log, string? userName, string? source);
    }
}
