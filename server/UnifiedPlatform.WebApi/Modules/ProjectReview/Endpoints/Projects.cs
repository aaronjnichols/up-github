using UnifiedPlatform.Common.Results;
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
                                    .Produces<List<Project>>(StatusCodes.Status200OK)
                                    .Produces<string>(StatusCodes.Status400BadRequest)
                                    .Produces<string>(StatusCodes.Status401Unauthorized)
                                    .Produces<string>(StatusCodes.Status403Forbidden)
                                    .RequireAuthorization();
        }

        public static async Task<IResult> GetProjectsForProjectManager(IProjectsService projectsService, string projectManager)
        {
            var projectsResult = await projectsService.GetProjectsForProjectManager(projectManager);

            return projectsResult.Match(
                onSuccess: projects => Results.Ok(projects),
                onFailure: error => Results.Problem(error.Description));
        }
    }
}
