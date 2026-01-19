using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence
{
    public static class DueDiligenceServicesEndpoints
    {
        public static void AddDueDiligenceServicesEndpoints(this WebApplication app, IModule module)
        {
            var path = UrlExtensions.CombineUrlPath(module.RootPath, "services");

            app.MapGet(path, GetAllAsync)
                .WithName("GetAllDueDiligenceServices")
                .WithTags("Due Diligence")
                .Produces<IEnumerable<DueDiligenceServiceViewModel>>(StatusCodes.Status200OK)
                .RequireAuthorization();

            app.MapGet(UrlExtensions.CombineUrlPath(path, "{id:int}"), GetByIdAsync)
                .WithName("GetDueDiligenceServiceById")
                .WithTags("Due Diligence")
                .Produces<DueDiligenceServiceViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization();

            app.MapPost(path, CreateAsync)
                .WithName("CreateDueDiligenceService")
                .WithTags("Due Diligence")
                .Produces<DueDiligenceServiceViewModel>(StatusCodes.Status201Created)
                .Produces(StatusCodes.Status409Conflict)
                .Produces(StatusCodes.Status400BadRequest)
                .Accepts<DueDiligenceServiceSubmission>("application/json")
                .RequireAuthorization();

            app.MapPost(UrlExtensions.CombineUrlPath(path, "{id:int}", "options"), CreateOptionAsync)
                .WithName("CreateDueDiligenceServiceOption")
                .WithTags("Due Diligence")
                .Produces<DueDiligenceServiceOptionViewModel>(StatusCodes.Status201Created)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status409Conflict)
                .Produces(StatusCodes.Status400BadRequest)
                .Accepts<DueDiligenceServiceOptionSubmission>("application/json")
                .RequireAuthorization();
        }

        public static async Task<IResult> GetAllAsync(IDueDiligenceServicesService service)
        {
            var services = await service.GetAllServicesAsync();
            return Results.Ok(services.Select(ToViewModel));
        }

        public static async Task<IResult> GetByIdAsync(int id, IDueDiligenceServicesService service)
        {
            var item = await service.GetServiceByIdAsync(id);
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        public static async Task<IResult> CreateAsync(
            [FromBody] DueDiligenceServiceSubmission submission,
            IDueDiligenceServicesService service)
        {
            try
            {
                var created = await service.CreateServiceAsync(submission);
                if (created == null)
                {
                    return Results.Conflict(new { Message = "A due diligence service with the same code already exists." });
                }

                return Results.Created($"/duediligence/services/{created.Id}", ToViewModel(created));
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { ex.Message });
            }
        }

        public static async Task<IResult> CreateOptionAsync(
            int id,
            [FromBody] DueDiligenceServiceOptionSubmission submission,
            IDueDiligenceServicesService service)
        {
            try
            {
                var created = await service.CreateServiceOptionAsync(id, submission);
                if (created == null)
                {
                    var serviceExists = await service.GetServiceByIdAsync(id);
                    return serviceExists == null
                        ? Results.NotFound()
                        : Results.Conflict(new { Message = "A due diligence service option with the same code already exists." });
                }

                return Results.Created($"/duediligence/services/{id}/options/{created.Id}", ToOptionViewModel(created));
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { ex.Message });
            }
        }

        private static DueDiligenceServiceViewModel ToViewModel(DueDiligenceService item)
            => new()
            {
                Id = item.Id,
                Code = item.Code,
                Name = item.Name,
                Description = item.Description,
                IsActive = item.IsActive,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy,
                Options = item.DueDiligenceServiceOptions
                    .Where(o => !o.IsDeleted)
                    .OrderBy(o => o.Name)
                    .Select(ToOptionViewModel)
                    .ToArray(),
                Outputs = item.DueDiligenceServiceOutputs
                    .Where(o => !o.IsDeleted)
                    .OrderBy(o => o.Name)
                    .Select(ToOutputViewModel)
                    .ToArray(),
                OutputOptions = item.DueDiligenceServiceOutputOptions
                    .Where(o => !o.IsDeleted)
                    .OrderBy(o => o.Name)
                    .Select(ToOutputOptionViewModel)
                    .ToArray()
            };

        private static DueDiligenceServiceOptionViewModel ToOptionViewModel(DueDiligenceServiceOption item)
            => new()
            {
                Id = item.Id,
                ServiceId = item.ServiceId,
                TypeCode = item.TypeCode,
                Code = item.Code,
                Name = item.Name,
                DefaultValue = item.DefaultValue,
                IsActive = item.IsActive,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy
            };

        private static DueDiligenceServiceOutputViewModel ToOutputViewModel(DueDiligenceServiceOutput item)
            => new()
            {
                Id = item.Id,
                ServiceId = item.ServiceId,
                Code = item.Code,
                Name = item.Name,
                IsActive = item.IsActive,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy
            };

        private static DueDiligenceServiceOutputOptionViewModel ToOutputOptionViewModel(DueDiligenceServiceOutputOption item)
            => new()
            {
                Id = item.Id,
                ServiceId = item.ServiceId,
                TypeCode = item.TypeCode,
                Code = item.Code,
                Name = item.Name,
                DefaultValue = item.DefaultValue,
                IsActive = item.IsActive,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy
            };
    }
}
