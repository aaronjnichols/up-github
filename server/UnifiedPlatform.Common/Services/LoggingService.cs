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
            var serializedData = SafeSerialize(log.Data);
            _unifiedPlatformDataContext.ClientLogs.Add(new UnifiedPlatform.Models.dboSchema.ClientLog
            {
                LogLevel = log.Level,
                LogMessage = log.Message,
                Data = serializedData,
                UserName = log.Username,
                Source = ResolveSource(log.Source, serializedData),
                TimestampUtc = ResolveTimestampUtc(log.Timestamp, serializedData)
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

        private static string? ResolveSource(string? fallbackSource, string serializedData)
        {
            if (TryGetStringProperty(serializedData, "source", out var source) && !string.IsNullOrWhiteSpace(source))
            {
                return source;
            }

            return fallbackSource;
        }

        private static long ResolveTimestampUtc(DateTime? fallbackTimestamp, string serializedData)
        {
            if (fallbackTimestamp.HasValue)
            {
                return new DateTimeOffset(fallbackTimestamp.Value.ToUniversalTime()).ToUnixTimeMilliseconds();
            }

            if (TryGetInt64Property(serializedData, "timestampUtc", out var timestampUtc))
            {
                return timestampUtc;
            }

            return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        private static bool TryGetStringProperty(string serializedData, string propertyName, out string? value)
        {
            value = null;
            if (!TryGetProperty(serializedData, propertyName, out var property))
            {
                return false;
            }

            if (property.ValueKind == JsonValueKind.String)
            {
                value = property.GetString();
                return true;
            }

            value = property.ToString();
            return true;
        }

        private static bool TryGetInt64Property(string serializedData, string propertyName, out long value)
        {
            value = 0;
            if (!TryGetProperty(serializedData, propertyName, out var property))
            {
                return false;
            }

            if (property.ValueKind == JsonValueKind.Number && property.TryGetInt64(out value))
            {
                return true;
            }

            if (property.ValueKind == JsonValueKind.String && long.TryParse(property.GetString(), out value))
            {
                return true;
            }

            return false;
        }

        private static bool TryGetProperty(string serializedData, string propertyName, out JsonElement property)
        {
            property = default;
            if (string.IsNullOrWhiteSpace(serializedData))
            {
                return false;
            }

            try
            {
                using var document = JsonDocument.Parse(serializedData);
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    return false;
                }

                if (!document.RootElement.TryGetProperty(propertyName, out var propertyValue))
                {
                    return false;
                }

                property = propertyValue.Clone();
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
