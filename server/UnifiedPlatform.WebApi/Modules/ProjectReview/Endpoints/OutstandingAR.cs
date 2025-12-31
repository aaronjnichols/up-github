using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.ProjectReview.Services;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Endpoints
{
    public static class OutstandingAR
    {
        public static void AddOutstandingAREndpoints(this WebApplication app, IModule module)
        {
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/outstandingar/alerts"), GetOutstandingARAlerts)
                                    .Produces<string>(StatusCodes.Status400BadRequest)
                                    .Produces<string>(StatusCodes.Status401Unauthorized)
                                    .Produces<string>(StatusCodes.Status403Forbidden)
                                    .RequireAuthorization();
        }

        public static async Task<IResult> GetOutstandingARAlerts(IOutstandingARService outstandingARService)
        {
            return Results.Ok(await outstandingARService.GetOutstandingARItems());
        }
    }
}
