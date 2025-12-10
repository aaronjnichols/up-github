namespace UnifiedPlatform.WebApi.Modules.Feedback.ViewModels
{
    public class FeedbackSubmission
    {
        /// <summary>
        /// The route or page where the feedback was submitted.
        /// </summary>
        public string? Route { get; set; }

        /// <summary>
        /// The feedback content submitted by the user.
        /// </summary>
        public required string Feedback { get; set; }
    }
}
