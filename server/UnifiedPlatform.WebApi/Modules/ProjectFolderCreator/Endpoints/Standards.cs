using UnifiedPlatform.Models.ProjectFolderCreatorSchema;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Security;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator
{
    public static class StandardEndpoints
    {
        public static void AddStandardEndpoints(this WebApplication app)
        {
            app.MapGet("/projectfoldercreator/standards", GetAllStandardsAsync)
                .WithName("GetAllStandards")
                .WithSummary("Get all standards")
                .Produces<IEnumerable<StandardViewModel>>(StatusCodes.Status200OK)
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorUserVerification);

            app.MapGet("/projectfoldercreator/standards/{id}", GetStandardByIdAsync)
                .WithName("GetStandardById")
                .WithSummary("Get standard by ID")
                .Produces<StandardDetailViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorUserVerification);

            app.MapPost("/projectfoldercreator/standards", CreateStandardAsync)
                .WithName("CreateStandard")
                .WithSummary("Create a new standard")
                .Produces<StandardViewModel>(StatusCodes.Status201Created)
                .Accepts<CreateStandardRequest>("application/json")
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification);

            app.MapPut("/projectfoldercreator/standards/{id}", UpdateStandardAsync)
                .WithName("UpdateStandard")
                .WithSummary("Update an existing standard")
                .Produces<StandardViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<UpdateStandardRequest>("application/json")
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification);

            app.MapDelete("/projectfoldercreator/standards/{id}", DeleteStandardAsync)
                .WithName("DeleteStandard")
                .WithSummary("Delete a standard")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification);

            app.MapPut("/projectfoldercreator/standards/{id}/reset", ResetStandardAsync)
                .WithName("ResetStandard")
                .WithSummary("Reset a standard")
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification);
        }

        private static async Task<IResult> GetAllStandardsAsync(IStandardService standardService)
        {
            var standards = await standardService.GetAllAsync();
            var viewModels = standards.Select(ToDetailViewModel);
            return Results.Ok(viewModels);
        }

        private static async Task<IResult> GetStandardByIdAsync(
            int id,
            IStandardService standardService)
        {
            var standard = await standardService.GetByIdAsync(id);

            if (standard == null)
                return Results.NotFound();

            var viewModel = ToDetailViewModel(standard);

            return Results.Ok(viewModel);
        }

        private static StandardDetailViewModel ToDetailViewModel(ProjectFolderCreatorStandard standard)
        {
            return new StandardDetailViewModel
            {
                Id = standard.Id,
                Name = standard.Name,
                Folders = standard.ProjectFolderCreatorFolders.Select(f => new FolderViewModel
                {
                    Id = f.Id,
                    Name = f.Name,
                    ParentFolderId = f.ParentFolderId
                }).ToList(),
                Servers = standard.Servers.Select(s => new ServerViewModel
                {
                    Id = s.Id,
                    Name = s.Name,
                    Alias = s.Alias,
                    BaseDirectory = s.BaseDirectory,
                    IsParentFolderRequired = s.IsParentFolderRequired,
                    OfficeId = s.OfficeId,
                    Office = new OfficeViewModel
                    {
                        Id = s.Office.Id,
                        Name = s.Office.Name
                    }
                }).ToList(),
                Files = standard.ProjectFolderCreatorFiles
                    .Select(file => new FileViewModel
                    {
                        Id = file.Id,
                        Name = file.Name,
                        FolderId = file.FolderId,
                        StandardId = file.StandardId
                    }).ToList()
            };
        }

        private static async Task<IResult> CreateStandardAsync(
            HttpContext httpContext,
            CreateStandardRequest request,
            IStandardService standardService)
        {
            var standard = new ProjectFolderCreatorStandard
            {
                Name = request.Name,
                IsEnabled = true,
            };

            var created = await standardService.CreateAsync(standard);
            var viewModel = new StandardViewModel
            {
                Id = created.Id,
                Name = created.Name
            };

            return Results.Created($"/projectfoldercreator/standards/{created.Id}", viewModel);
        }

        private static async Task<IResult> UpdateStandardAsync(
            int id,
            UpdateStandardRequest request,
            IStandardService standardService)
        {
            var standard = new ProjectFolderCreatorStandard
            {
                Name = request.Name
            };

            var updated = await standardService.UpdateAsync(id, standard);
            if (updated == null)
                return Results.NotFound();

            var viewModel = new StandardViewModel
            {
                Id = updated.Id,
                Name = updated.Name
            };

            return Results.Ok(viewModel);
        }

        private static async Task<IResult> DeleteStandardAsync(
            int id,
            IStandardService standardService)
        {
            var deleted = await standardService.DeleteAsync(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static async Task<IResult> ResetStandardAsync(
            int id,
            IStandardService standardService)
        {
            var standardReset = await standardService.ResetAsync(id);

            if (standardReset == false)
                return Results.InternalServerError();

            return Results.Ok();
        }
    }
}
