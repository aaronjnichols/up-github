using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence
{
    public static class DueDiligenceServiceOutputsEndpoints
    {
        public static void AddDueDiligenceServiceOutputsEndpoints(this WebApplication app, IModule module)
        {
            var servicesPath = UrlExtensions.CombineUrlPath(module.RootPath, "services");

            var outputsPath = UrlExtensions.CombineUrlPath(servicesPath, "{serviceId:int}", "outputs");

            app.MapGet(outputsPath, GetOutputsByServiceIdAsync)
                .WithName("GetDueDiligenceServiceOutputs")
                .WithTags("Due Diligence")
                .Produces<IEnumerable<DueDiligenceServiceOutputViewModel>>(StatusCodes.Status200OK)
                .RequireAuthorization();

            app.MapPost(outputsPath, CreateOutputAsync)
                .WithName("CreateDueDiligenceServiceOutput")
                .WithTags("Due Diligence")
                .Produces<DueDiligenceServiceOutputViewModel>(StatusCodes.Status201Created)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status409Conflict)
                .Produces(StatusCodes.Status400BadRequest)
                .Accepts<DueDiligenceServiceOutputSubmission>("application/json")
                .RequireAuthorization();

            var outputOptionsPath = UrlExtensions.CombineUrlPath(servicesPath, "{serviceId:int}", "outputoptions");

            app.MapGet(outputOptionsPath, GetOutputOptionsByServiceIdAsync)
                .WithName("GetDueDiligenceServiceOutputOptions")
                .WithTags("Due Diligence")
                .Produces<IEnumerable<DueDiligenceServiceOutputOptionViewModel>>(StatusCodes.Status200OK)
                .RequireAuthorization();

            app.MapPost(outputOptionsPath, CreateOutputOptionAsync)
                .WithName("CreateDueDiligenceServiceOutputOption")
                .WithTags("Due Diligence")
                .Produces<DueDiligenceServiceOutputOptionViewModel>(StatusCodes.Status201Created)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status409Conflict)
                .Produces(StatusCodes.Status400BadRequest)
                .Accepts<DueDiligenceServiceOutputOptionSubmission>("application/json")
                .RequireAuthorization();
        }

        public static async Task<IResult> GetOutputsByServiceIdAsync(int serviceId, IDueDiligenceServiceOutputsService service)
        {
            var outputs = await service.GetOutputsByServiceIdAsync(serviceId);
            return Results.Ok(outputs.Select(ToViewModel));
        }

        public static async Task<IResult> CreateOutputAsync(
            int serviceId,
            [FromBody] DueDiligenceServiceOutputSubmission submission,
            IDueDiligenceServiceOutputsService service,
            IDueDiligenceServicesService dueDiligenceServicesService)
        {
            try
            {
                var created = await service.CreateOutputAsync(serviceId, submission);
                if (created == null)
                {
                    var serviceExists = await dueDiligenceServicesService.GetServiceByIdAsync(serviceId);
                    return serviceExists == null
                        ? Results.NotFound()
                        : Results.Conflict(new { Message = "A due diligence service output with the same code already exists." });
                }

                return Results.Created($"/duediligence/services/{serviceId}/outputs/{created.Id}", ToViewModel(created));
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { ex.Message });
            }
        }

        public static async Task<IResult> GetOutputOptionsByServiceIdAsync(int serviceId, IDueDiligenceServiceOutputsService service)
        {
            var options = await service.GetOutputOptionsByServiceIdAsync(serviceId);
            return Results.Ok(options.Select(ToViewModel));
        }

        public static async Task<IResult> CreateOutputOptionAsync(
            int serviceId,
            [FromBody] DueDiligenceServiceOutputOptionSubmission submission,
            IDueDiligenceServiceOutputsService service,
            IDueDiligenceServicesService dueDiligenceServicesService)
        {
            try
            {
                var created = await service.CreateOutputOptionAsync(serviceId, submission);
                if (created == null)
                {
                    var serviceExists = await dueDiligenceServicesService.GetServiceByIdAsync(serviceId);
                    return serviceExists == null
                        ? Results.NotFound()
                        : Results.Conflict(new { Message = "A due diligence service output option with the same code already exists." });
                }

                return Results.Created($"/duediligence/services/{serviceId}/outputoptions/{created.Id}", ToViewModel(created));
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { ex.Message });
            }
        }

        private static DueDiligenceServiceOutputViewModel ToViewModel(DueDiligenceServiceOutput item)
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

        private static DueDiligenceServiceOutputOptionViewModel ToViewModel(DueDiligenceServiceOutputOption item)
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
