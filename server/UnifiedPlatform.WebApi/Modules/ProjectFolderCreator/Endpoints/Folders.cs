using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Models.ProjectFolderCreatorSchema;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Security;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator
{
    public static class FolderEndpoints
    {
        public static void AddFolderEndpoints(this WebApplication app)
        {
            app.MapGet("/projectfoldercreator/folders/{id}", GetFolderByIdAsync)
                .WithName("GetFolderById")
                .WithSummary("Get folder by ID")
                .Produces<FolderViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorUserVerification);

            app.MapPost("/projectfoldercreator/folders", CreateFolderAsync)
                .WithName("CreateFolder")
                .WithSummary("Create a new folder")
                .Produces<FolderViewModel>(StatusCodes.Status201Created)
                .Accepts<CreateFolderRequest>("application/json")
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification);

            app.MapPut("/projectfoldercreator/folders/{id}", UpdateFolderAsync)
                .WithName("UpdateFolder")
                .WithSummary("Update an existing folder")
                .Produces<FolderViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<UpdateFolderRequest>("application/json")
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification);

            app.MapDelete("/projectfoldercreator/folders/{id}", DeleteFolderAsync)
                .WithName("DeleteFolder")
                .WithSummary("Delete a folder")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification);
        }

        private static async Task<IResult> GetFolderByIdAsync(
            int id,
            IFolderService folderService)
        {
            var folder = await folderService.GetByIdAsync(id);
            if (folder == null)
                return Results.NotFound();

            var viewModel = new FolderViewModel
            {
                Id = folder.Id,
                Name = folder.Name,
                StandardId = folder.StandardId,
                ParentFolderId = folder.ParentFolderId
            };

            return Results.Ok(viewModel);
        }

        private static async Task<IResult> CreateFolderAsync(
            [FromBody] CreateFolderRequest request,
            IFolderService folderService)
        {
            var folder = new ProjectFolderCreatorFolder
            {
                Name = request.Name,
                StandardId = request.StandardId,
                ParentFolderId = request.ParentFolderId
            };

            var created = await folderService.CreateAsync(folder);
            var viewModel = new FolderViewModel
            {
                Id = created.Id,
                Name = created.Name,
                StandardId = created.StandardId,
                ParentFolderId = created.ParentFolderId
            };

            return Results.Created($"/projectfoldercreator/folders/{created.Id}", viewModel);
        }

        private static async Task<IResult> UpdateFolderAsync(
            int id,
            [FromBody] UpdateFolderRequest request,
            IFolderService folderService)
        {
            var folder = new ProjectFolderCreatorFolder
            {
                Name = request.Name,
                ParentFolderId = request.ParentFolderId
            };

            var updated = await folderService.UpdateAsync(id, folder);
            if (updated == null)
                return Results.NotFound();

            var viewModel = new FolderViewModel
            {
                Id = updated.Id,
                Name = updated.Name,
                StandardId = updated.StandardId,
                ParentFolderId = updated.ParentFolderId
            };

            return Results.Ok(viewModel);
        }

        private static async Task<IResult> DeleteFolderAsync(
            int id,
            IFolderService folderService)
        {
            var deleted = await folderService.DeleteAsync(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }
    }
}
