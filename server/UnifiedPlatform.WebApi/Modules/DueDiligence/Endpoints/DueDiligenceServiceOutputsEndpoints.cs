using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Security;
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
                .RequireAuthorization(DueDiligenceAuthorizationPolicies.DueDiligenceAdminVerification);

            var outputOptionsPath = UrlExtensions.CombineUrlPath(outputsPath, "{outputId:int}", "options");

            app.MapGet(outputOptionsPath, GetOptionsByOutputIdAsync)
                .WithName("GetDueDiligenceServiceOutputOptions")
                .WithTags("Due Diligence")
                .Produces<IEnumerable<DueDiligenceServiceOutputOptionViewModel>>(StatusCodes.Status200OK)
                .RequireAuthorization();

            app.MapPost(outputOptionsPath, CreateOptionAsync)
                .WithName("CreateDueDiligenceServiceOutputOption")
                .WithTags("Due Diligence")
                .Produces<DueDiligenceServiceOutputOptionViewModel>(StatusCodes.Status201Created)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status409Conflict)
                .Produces(StatusCodes.Status400BadRequest)
                .Accepts<DueDiligenceServiceOutputOptionSubmission>("application/json")
                .RequireAuthorization(DueDiligenceAuthorizationPolicies.DueDiligenceAdminVerification);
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
                return Error.Validation(ex.Message).ToProblemResult();
            }
        }

        public static async Task<IResult> GetOptionsByOutputIdAsync(int outputId, IDueDiligenceServiceOutputsService service)
        {
            var options = await service.GetOptionsByOutputIdAsync(outputId);
            return Results.Ok(options.Select(ToViewModel));
        }

        public static async Task<IResult> CreateOptionAsync(
            int serviceId,
            int outputId,
            [FromBody] DueDiligenceServiceOutputOptionSubmission submission,
            IDueDiligenceServiceOutputsService service)
        {
            try
            {
                var created = await service.CreateOptionAsync(outputId, submission);
                if (created == null)
                {
                    return Results.NotFound();
                }

                return Results.Created($"/duediligence/services/{serviceId}/outputs/{outputId}/options/{created.Id}", ToViewModel(created));
            }
            catch (ArgumentException ex)
            {
                return Error.Validation(ex.Message).ToProblemResult();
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
                ServiceOutputId = item.ServiceOutputId,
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
