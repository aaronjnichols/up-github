
using UnifiedPlatform.Common.Models;

namespace UnifiedPlatform.Common.Services
{
    public interface ILoggingService
    {
        Task Log(ClientLogViewModel log);
    }
}
