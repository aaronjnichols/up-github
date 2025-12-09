using Dapper;
using Microsoft.Data.SqlClient;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Feedback.ViewModels;

namespace UnifiedPlatform.WebApi.Feedback.Services
{
    public class FeedbackService : IFeedbackService
    {
        private readonly string _unifiedPlatformConnectionString;

        public FeedbackService(IConfigurationService configurationService)
        {
            _unifiedPlatformConnectionString = configurationService.UnifiedPlatformConnectionString;
        }

        public async Task SubmitFeedback(FeedbackSubmission feedback, string? userName)
        {
            using var connection = new SqlConnection(_unifiedPlatformConnectionString);

            var sql = """
                    INSERT INTO FeedbackEntries (FeedbackText, UserName, SubmittedDate)
                    VALUES (@FeedbackText, @UserName, @SubmittedDate)
                """;

            await connection.ExecuteAsync(sql, new
            {
                FeedbackText = feedback.Feedback,
                UserName = userName,
                SubmittedDate = DateTime.UtcNow
            });
        }
    }
}
