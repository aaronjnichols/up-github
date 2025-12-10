using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Models.ProjectFolderCreatorSchema;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Security;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator
{
    public static class OfficeEndpoints
    {
        public static void AddOfficeEndpoints(this WebApplication app)
        {
            app.MapGet("/projectfoldercreator/offices", GetAllOfficesAsync)
                .WithName("GetAllOffices")
                .WithSummary("Get all offices")
                .Produces<IEnumerable<OfficeViewModel>>(StatusCodes.Status200OK)
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorUserVerification);

            app.MapGet("/projectfoldercreator/offices/{id}", GetOfficeByIdAsync)
                .WithName("GetOfficeById")
                .WithSummary("Get office by ID")
                .Produces<OfficeDetailViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorUserVerification);

            app.MapPost("/projectfoldercreator/offices", CreateOfficeAsync)
                .WithName("CreateOffice")
                .WithSummary("Create a new office")
                .Produces<OfficeViewModel>(StatusCodes.Status201Created)
                .Accepts<CreateOfficeRequest>("application/json")
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification);

            app.MapPut("/projectfoldercreator/offices/{id}", UpdateOfficeAsync)
                .WithName("UpdateOffice")
                .WithSummary("Update an existing office")
                .Produces<OfficeViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<UpdateOfficeRequest>("application/json")
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification);

            app.MapDelete("/projectfoldercreator/offices/{id}", DeleteOfficeAsync)
                .WithName("DeleteOffice")
                .WithSummary("Delete an office")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification);
        }

        private static async Task<IResult> GetAllOfficesAsync(IOfficeService officeService)
        {
            var offices = await officeService.GetAllAsync();
            var viewModels = offices.Select(o => new OfficeViewModel
            {
                Id = o.Id,
                Name = o.Name
            });
            return Results.Ok(viewModels);
        }

        private static async Task<IResult> GetOfficeByIdAsync(
            int id,
            IOfficeService officeService)
        {
            var office = await officeService.GetByIdAsync(id);
            if (office == null)
                return Results.NotFound();

            var viewModel = new OfficeDetailViewModel
            {
                Id = office.Id,
                Name = office.Name,
                Servers = office.ProjectFolderCreatorServers.Select(s => new ServerViewModel
                {
                    Id = s.Id,
                    Name = s.Name,
                    Alias = s.Alias,
                    BaseDirectory = s.BaseDirectory,
                    OfficeId = s.OfficeId,
                    Office = new OfficeViewModel
                    {
                        Id = s.Office.Id,
                        Name = s.Office.Name
                    }
                }).ToList()
            };

            return Results.Ok(viewModel);
        }

        private static async Task<IResult> CreateOfficeAsync(
            [FromBody] CreateOfficeRequest request,
            IOfficeService officeService)
        {
            var office = new ProjectFolderCreatorOffice
            {
                Name = request.Name
            };

            var created = await officeService.CreateAsync(office);
            var viewModel = new OfficeViewModel
            {
                Id = created.Id,
                Name = created.Name
            };

            return Results.Created($"/projectfoldercreator/offices/{created.Id}", viewModel);
        }

        private static async Task<IResult> UpdateOfficeAsync(
            int id,
            [FromBody] UpdateOfficeRequest request,
            IOfficeService officeService)
        {
            var office = new ProjectFolderCreatorOffice
            {
                Name = request.Name
            };

            var updated = await officeService.UpdateAsync(id, office);
            if (updated == null)
                return Results.NotFound();

            var viewModel = new OfficeViewModel
            {
                Id = updated.Id,
                Name = updated.Name
            };

            return Results.Ok(viewModel);
        }

        private static async Task<IResult> DeleteOfficeAsync(
            int id,
            IOfficeService officeService)
        {
            var deleted = await officeService.DeleteAsync(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }
    }
}
