using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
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

        public async Task Log(ClientLogViewModel log)
        {
            using (var connection = new SqlConnection(biConnectionString))
            {

                var sql = """
                          INSERT INTO ClientLogs (LogLevel, LogMessage, Data, UserName, Source)
                          VALUES (@LogLevel, @LogMessage, @Data, @UserName, @Source)
                          """;

                await connection.ExecuteAsync(sql, new
                {
                    Level = log.Level,
                    Message = log.Message,
                    Data = SafeSerialize(log.Data),
                    UserName = log.Username,
                    Source = log.Source
                });
            }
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
