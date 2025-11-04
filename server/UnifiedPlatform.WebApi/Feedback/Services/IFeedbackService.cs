using UnifiedPlatform.WebApi.Feedback.ViewModels;

namespace UnifiedPlatform.WebApi.Feedback.Services
{
    public interface IFeedbackService
    {
        Task SubmitFeedback(FeedbackSubmission feedback, string? userName);
    }
}
