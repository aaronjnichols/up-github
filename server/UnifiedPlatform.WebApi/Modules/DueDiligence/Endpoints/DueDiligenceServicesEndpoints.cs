using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Security;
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
                .RequireAuthorization(DueDiligenceAuthorizationPolicies.DueDiligenceAdminVerification);

            app.MapPut(UrlExtensions.CombineUrlPath(path, "{id:int}"), UpdateAsync)
                .WithName("UpdateDueDiligenceService")
                .WithTags("Due Diligence")
                .Produces<DueDiligenceServiceViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status409Conflict)
                .Produces(StatusCodes.Status400BadRequest)
                .Accepts<DueDiligenceServiceSubmission>("application/json")
                .RequireAuthorization(DueDiligenceAuthorizationPolicies.DueDiligenceAdminVerification);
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
                return Error.Validation(ex.Message).ToProblemResult();
            }
        }

        public static async Task<IResult> UpdateAsync(
            int id,
            [FromBody] DueDiligenceServiceSubmission submission,
            IDueDiligenceServicesService service)
        {
            try
            {
                var updated = await service.UpdateServiceAsync(id, submission);
                if (updated == null)
                {
                    var existing = await service.GetServiceByIdAsync(id);
                    return existing == null
                        ? Results.NotFound()
                        : Results.Conflict(new { Message = "A due diligence service with the same code already exists." });
                }

                return Results.Ok(ToViewModel(updated));
            }
            catch (ArgumentException ex)
            {
                return Error.Validation(ex.Message).ToProblemResult();
            }
        }

        private static DueDiligenceServiceViewModel ToViewModel(DueDiligenceService item)
            => new()
            {
                Id = item.Id,
                Code = item.Code,
                Name = item.Name,
                Description = item.Description,
                BaseUrl = item.BaseUrl,
                IsActive = item.IsActive,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy,
                Outputs = item.DueDiligenceServiceOutputs
                    .Where(o => !o.IsDeleted)
                    .OrderBy(o => o.Name)
                    .Select(ToOutputViewModel)
                    .ToArray(),
                Options = item.DueDiligenceServiceOptions
                    .Where(o => !o.IsDeleted)
                    .OrderBy(o => o.Name)
                    .Select(o => ToOptionViewModel(item.Code, o))
                    .ToArray()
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
                ModifiedBy = item.ModifiedBy,
                Options = item.DueDiligenceServiceOutputOptions
                    .Where(o => !o.IsDeleted)
                    .OrderBy(o => o.Name)
                    .Select(ToOutputOptionViewModel)
                    .ToArray()
            };

        private static DueDiligenceServiceOutputOptionViewModel ToOutputOptionViewModel(DueDiligenceServiceOutputOption item)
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

        private static DueDiligenceServiceOptionViewModel ToOptionViewModel(string serviceCode, DueDiligenceServiceOption item)
            => new()
            {
                Id = item.Id,
                ServiceId = item.ServiceId,
                TypeCode = item.TypeCode,
                Code = item.Code,
                Name = item.Name,
                DefaultValue = NormalizeOptionDefaultValue(serviceCode, item),
                Metadata = item.Metadata,
                IsActive = item.IsActive,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy
            };

        private static string NormalizeOptionDefaultValue(string serviceCode, DueDiligenceServiceOption item)
        {
            if (serviceCode.Equals("USGS_TOPO", StringComparison.OrdinalIgnoreCase)
                && item.Code.Equals("INCLUDE_LAZ", StringComparison.OrdinalIgnoreCase)
                && item.TypeCode.Equals("Boolean", StringComparison.OrdinalIgnoreCase)
                && bool.TryParse(item.DefaultValue, out var boolValue))
            {
                return boolValue ? "true" : "false";
            }

            return item.DefaultValue;
        }
    }
}
