using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.WebApi.Logging.Services;
using UnifiedPlatform.WebApi.Logging.ViewModels;

namespace UnifiedPlatform.WebApi.Logging.Endpoints
{
    public static class LoggingEndpoints
    {
        public static void AddLoggingEndpoints(this WebApplication app)
        {
            app.MapPost("/api/log", async ([FromBody] ClientLogViewModel log, [FromServices] ILoggingService loggingService, HttpContext context) =>
            {
                var userName = context.User.Identity?.Name;
                var source = context.Request.Headers["Referer"].ToString();

                await loggingService.Log(log, userName, source);

                return Results.Ok();
            });
        }
    }
}
