using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Security;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator
{
    public static class ProjectFolders
    {
        public static void AddProjectFolderEndpoints(this WebApplication app)
        {
            app.MapGet("/projectfoldercreator/projectfolders", GetProjectFoldersAsync)
                .WithName("GetProjectFolders")
                .WithSummary("Retrieve a list of recently queued project folder entries")
                .Produces<List<ProjectFolderQueueEntryViewModel>>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status500InternalServerError)
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorUserVerification);

            app.MapGet("/projectfoldercreator/projectfolders/{id}/log", GetProjectFolderLogAsync)
                .WithName("GetProjectFolderLogById")
                .WithSummary("Retrieve the log for a specific project folder queue entry by its ID")
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorUserVerification);

            app.MapPost("/projectfoldercreator/projectfolders", CreateProjectFolderAsync)
                .WithName("CreateProjectFolder")
                .WithSummary("Create a project folder on a specified server according to a standard")
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status400BadRequest)
                .Accepts<CreateProjectFolderRequest>("application/json")
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorUserVerification);
        }

        private static async Task<IResult> GetProjectFoldersAsync(
            IProjectFolderCreatorService projectFolderCreatorService,
            int skip = 0,
            int take = 1000)
        {
            try
            {
                var result = await projectFolderCreatorService.GetRecentlyQueuedProjectFolders(skip, take);

                return Results.Ok(result.Select(x => new ProjectFolderQueueEntryViewModel
                {
                    Id = x.Id,
                    StandardId = x.StandardId,
                    ServerName = x.ServerName,
                    BaseDirectory = x.BaseDirectory,
                    ProjectNumber = x.ProjectNumber,
                    ProjectName = x.ProjectName,
                    ParentFolderName = x.ParentFolderName,
                    ScriptPath = x.ScriptPath,
                    IsCompleted = x.IsCompleted,
                    IsErrored = x.IsErrored,
                    CreatedUtc = x.CreatedUtc,
                    CreatedBy = x.CreatedBy,
                    ModifiedUtc = x.ModifiedUtc,
                    ModifiedBy = x.ModifiedBy
                }));
            }
            catch (Exception ex)
            {
                return Results.InternalServerError(ex.Message);
            }
        }

        private static async Task<IResult> GetProjectFolderLogAsync(
            IProjectFolderCreatorService projectFolderCreatorService,
            int id
        )
        {
            try
            {
                var log = await projectFolderCreatorService.GetProjectFolderQueueEntryLog(id);

                if (string.IsNullOrEmpty(log))
                    return Results.NotFound();

                return Results.Ok(log);
            }
            catch (Exception ex)
            {
                return Results.InternalServerError(ex.Message);
            }
        }

        private static async Task<IResult> CreateProjectFolderAsync(
            CreateProjectFolderRequest request,
            IProjectFolderCreatorService projectFolderCreatorService
        )
        {
            try
            {
                var result = await projectFolderCreatorService.QueueCreateProjectFolder(request);

                if (!result)
                    return Results.BadRequest("Failed to queue project folder creation request.");

                return Results.Ok();
            }
            catch (Exception ex)
            {
                return Results.InternalServerError(ex.Message);
            }
        }
    }
}
