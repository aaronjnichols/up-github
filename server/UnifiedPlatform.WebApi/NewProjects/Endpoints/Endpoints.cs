using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.WebApi.ProjectsByDay.Services;
using UnifiedPlatform.WebApi.ProjectsByDay.ViewModels;

namespace UnifiedPlatform.WebApi.ProjectsByDay.Endpoints
{
    public static class Endpoints
    {
        public static void AddNewProjectsEndpoints(this WebApplication app)
        {
            app.MapGet("/new-projects", GetProjectSummariesForDateRange)
                .WithName("GetProjectsForDay")
                .WithSummary("Gets newly signed projects and proposals")
                .WithDescription("Retrieves a list of projects and proposals signed within the specified date range. The date range cannot exceed 100 days.")
                .WithOpenApi(operation =>
                {
                    operation.Parameters[0].Description = "Start date as Unix timestamp in milliseconds";
                    operation.Parameters[1].Description = "End date as Unix timestamp in milliseconds";
                    operation.Parameters[2].Description = "Timezone offset in hours (default: -5.0 for EST)";
                    return operation;
                })
                .Produces<List<ProjectSummary>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest);
        }

        public static async Task<IResult> GetProjectSummariesForDateRange(HttpContext httpContext, [FromQuery] long startDate, [FromQuery] long endDate, [FromQuery] double? offset, IVisionService visionService)
        {
            if (httpContext.User is null || httpContext.User.Identity is null || string.IsNullOrWhiteSpace(httpContext.User.Identity.Name))
            {
                return Results.BadRequest("Unable to determine current user");
            }

            var defaultOffset = -5.0;
            var timezoneOffset = TimeSpan.FromHours(offset ?? defaultOffset);
            var startDateTimeOffset = DateTimeOffset.FromUnixTimeMilliseconds(startDate);
            var endDateTimeOffset = DateTimeOffset.FromUnixTimeMilliseconds(endDate);

            var startDateTimeWithOffset = startDateTimeOffset.ToOffset(timezoneOffset);
            var endDateTimeWithOffset = endDateTimeOffset.ToOffset(timezoneOffset);

            var totalDays = (endDateTimeWithOffset.Date - startDateTimeWithOffset.Date).TotalDays;

            if (totalDays > 100)
                return Results.BadRequest("Date range cannot exceed 100 days");

            var results = await visionService.GetProjectSummariesForDateRangeAsync(
                DateOnly.FromDateTime(startDateTimeWithOffset.DateTime),
                DateOnly.FromDateTime(endDateTimeWithOffset.DateTime)
            );

            return Results.Ok(results);
        }
    }
}
