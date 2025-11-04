using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.WebApi.Feedback.Services;
using UnifiedPlatform.WebApi.Feedback.ViewModels;

namespace UnifiedPlatform.WebApi.Feedback.Endpoints
{
    public static class FeedbackEndpoints
    {
        public static void AddFeedbackEndpoints(this WebApplication app)
        {
            app.MapPost("/feedback", SubmitFeedback)
                .WithName("SubmitFeedback")
                .WithOpenApi()
                .WithSummary("Submit user feedback")
                .WithDescription("Submits feedback from the authenticated user. The feedback is associated with the current user's identity.")
                .Produces(StatusCodes.Status200OK, typeof(void), "application/json")
                .Produces(StatusCodes.Status500InternalServerError, typeof(void), "application/json")
                .Accepts<FeedbackSubmission>("application/json");
        }

        private static async Task<IResult> SubmitFeedback(
            [FromBody] FeedbackSubmission feedback,
            [FromServices] IFeedbackService feedbackService,
            HttpContext context)
        {
            try
            {
                var userName = context.User.Identity?.Name;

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
