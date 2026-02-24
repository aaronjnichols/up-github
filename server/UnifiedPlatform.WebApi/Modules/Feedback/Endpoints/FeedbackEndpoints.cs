using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.Feedback.Services;
using UnifiedPlatform.WebApi.Modules.Feedback.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Feedback
{
    public static class FeedbackEndpoints
    {
        public static void AddFeedbackEndpoints(this WebApplication app, IModule module)
        {
            app.MapPost(module.RootPath, SubmitFeedback)
                .WithName("SubmitFeedback")
                .WithSummary("Submit user feedback")
                .WithDescription("Submits feedback from the authenticated user. The feedback is associated with the current user's identity.")
                .Produces(StatusCodes.Status200OK, typeof(void), "application/json")
                .Produces(StatusCodes.Status500InternalServerError, typeof(void), "application/json")
                .Accepts<FeedbackSubmission>("application/json");
        }

        private static async Task<IResult> SubmitFeedback(
            [FromBody] FeedbackSubmission feedback,
            ICurrentUserService currentUserService,
            IFeedbackService feedbackService,
            HttpContext context)
        {
            try
            {
                var userName = currentUserService.GetCurrentUser();
                await feedbackService.SubmitFeedback(feedback, userName);
                return Results.Ok();
            }
            catch
            {
                return Results.StatusCode(500);
            }
        }
    }
}
