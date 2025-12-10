using UnifiedPlatform.WebApi.Modules.Feedback.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Feedback.Services
{
    public interface IFeedbackService
    {
        Task SubmitFeedback(FeedbackSubmission feedback, string? userName);
    }
}
