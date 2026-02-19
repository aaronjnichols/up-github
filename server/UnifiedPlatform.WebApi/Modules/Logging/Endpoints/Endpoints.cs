using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.WebApi.Modules.Logging
{
    public static class Endpoints
    {
        public static void AddLoggingEndpoints(this WebApplication app, IModule module)
        {
            app.MapPost(module.RootPath, async ([FromBody] ClientLogViewModel log, ILoggingService loggingService, HttpContext context) =>
            {
                log.Username = context.User.Identity?.Name ?? "Unauthenticated User";
                log.Source = context.Request.Headers["Referer"].ToString();

                await loggingService.Log(log);

                return Results.Ok();
            }).AllowAnonymous();
        }
    }
}
