using Dapper;
using Microsoft.Data.SqlClient;
using System.Text.Json;
using UnifiedPlatform.WebApi.Logging.ViewModels;
using UnifiedPlatform.WebApi.Services;

namespace UnifiedPlatform.WebApi.Logging.Services
{
    public class LoggingService : ILoggingService
    {
        private readonly string biConnectionString;

        public LoggingService(IConnectionStringsService connectionStringsService)
        { 
            biConnectionString = connectionStringsService.BIConnectionString;
        }

        public async Task Log(ClientLogViewModel log, string? userName, string? source)
        {
            try
            {
                using var connection = new SqlConnection(biConnectionString);

                var sql = """
                    INSERT INTO ClientLogs (LogLevel, LogMessage, Data, UserName, Source)
                    VALUES (@LogLevel, @LogMessage, @Data, @UserName, @Source)
                """;

                await connection.ExecuteAsync(sql, new
                {
                    LogLevel = log.Level,
                    LogMessage = log.Message,
                    Data = log.Data != null ? JsonSerializer.Serialize(log.Data) : null,
                    UserName = userName,
                    Source = source
                });
            }
            catch
            {
            }
        }
    }
}
