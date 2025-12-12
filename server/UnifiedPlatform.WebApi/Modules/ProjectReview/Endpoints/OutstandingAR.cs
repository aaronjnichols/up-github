using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules;
using UnifiedPlatform.WebApi.ProjectReview.Services;

namespace UnifiedPlatform.WebApi.ProjectReview.Endpoints
{
    public static class OutstandingAR
    {
        public static void AddOutstandingAREndpoints(this WebApplication app, IModule module)
        {
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/outstandingar/alerts"), GetOutstandingARAlerts);
        }

        public static async Task<IResult> GetOutstandingARAlerts(IOutstandingARService outstandingARService)
        {
            return Results.Ok(await outstandingARService.GetOutstandingARItems());
        }
    }
}
