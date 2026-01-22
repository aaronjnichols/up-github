using UnifiedPlatform.WebApi.Modules.ProjectReview.Security;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Middleware
{
    public class ProjectManagerContextMiddleware
    {
        private readonly RequestDelegate _next;

        public ProjectManagerContextMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, IUserContext userContext)
        {
            if (context.Request.Path.StartsWithSegments("/projectreview", StringComparison.OrdinalIgnoreCase))
            {
                if (context.Request.Query.TryGetValue("projectManager", out var projectManagerValue))
                {
                    var projectManager = projectManagerValue.ToString();

                    if (!string.IsNullOrWhiteSpace(projectManager))
                    {
                        var setEmployeeResult = await userContext.SetCurrentEmployee(projectManager);

                        if (setEmployeeResult.IsFailure || !setEmployeeResult.Value)
                        {
                            context.Response.StatusCode = StatusCodes.Status403Forbidden;
                            await context.Response.WriteAsync("Forbidden");
                            return;
                        }
                    }
                }
            }

            await _next(context);
        }
    }
}
