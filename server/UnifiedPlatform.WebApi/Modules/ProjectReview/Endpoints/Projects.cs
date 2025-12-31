using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.ProjectReview.Services;
using UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Endpoints
{
    public static class Projects
    {
        public static void AddProjectEndpoints(this WebApplication app, IModule module)
        {
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/projects/{projectManager}"), GetProjectsForProjectManager)
                                    .Produces<string>(StatusCodes.Status400BadRequest)
                                    .Produces<string>(StatusCodes.Status401Unauthorized)
                                    .Produces<string>(StatusCodes.Status403Forbidden)
                                    .RequireAuthorization();
        }

        public static async Task<IResult> GetProjectsForProjectManager(IProjectsService projectsService, string projectManager)
        {
            List<Project> projects = await projectsService.GetProjectsForProjectManager(projectManager);
            return Results.Ok(projects);
        }
    }
}
