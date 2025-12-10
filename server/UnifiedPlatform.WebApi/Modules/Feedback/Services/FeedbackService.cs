using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.WebApi.Modules.Feedback.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Feedback.Services
{
    public class FeedbackService : IFeedbackService
    {
        private readonly UnifiedPlatformDataContext _dbContext;

        public FeedbackService(UnifiedPlatformDataContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task SubmitFeedback(FeedbackSubmission feedback, string? userName)
        {
            _dbContext.FeedbackEntries.Add(new FeedbackEntry
            {
                Route = feedback.Route ?? "Unknown",
                FeedbackText = feedback.Feedback
            });
            await _dbContext.SaveChangesAsync();
        }
    }
}
