using System.Text.Json;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Models;

namespace UnifiedPlatform.Common.Services
{
    public class LoggingService : ILoggingService
    {
        private readonly UnifiedPlatformDataContext _unifiedPlatformDataContext;

        public LoggingService(UnifiedPlatformDataContext unifiedPlatformDataContext)
        {
            _unifiedPlatformDataContext = unifiedPlatformDataContext;
        }

        public async Task Log(ClientLogViewModel log)
        {
            _unifiedPlatformDataContext.ClientLogs.Add(new UnifiedPlatform.Models.dboSchema.ClientLog
            {
                LogLevel = log.Level,
                LogMessage = log.Message,
                Data = SafeSerialize(log.Data),
                UserName = log.Username,
                Source = log.Source,
                TimestampUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            });

            await _unifiedPlatformDataContext.SaveChangesAsync();
        }

        private string SafeSerialize(object? data)
        {
            if (data == null)
            {
                return string.Empty;
            }

            try
            {
                return JsonSerializer.Serialize(data);
            }
            catch
            {
                return "Serialization Failed";
            }
        }
    }
}
