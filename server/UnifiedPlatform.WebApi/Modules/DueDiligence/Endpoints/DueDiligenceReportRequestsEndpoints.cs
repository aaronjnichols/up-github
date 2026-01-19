using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence
{
    public static class DueDiligenceReportRequestsEndpoints
    {
        public static void AddDueDiligenceReportRequestsEndpoints(this WebApplication app, IModule module)
        {
            var path = UrlExtensions.CombineUrlPath(module.RootPath, "reportrequests");

            app.MapGet(path, GetAllAsync)
                .WithName("GetAllDueDiligenceReportRequests")
                .WithTags("Due Diligence")
                .Produces<IEnumerable<DueDiligenceReportRequestViewModel>>(StatusCodes.Status200OK)
                .RequireAuthorization();

            app.MapGet(UrlExtensions.CombineUrlPath(path, "{id:int}"), GetByIdAsync)
                .WithName("GetDueDiligenceReportRequestById")
                .WithTags("Due Diligence")
                .Produces<DueDiligenceReportRequestViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization();

            app.MapPost(path, CreateAsync)
                .WithName("CreateDueDiligenceReportRequest")
                .WithTags("Due Diligence")
                .Produces<DueDiligenceReportRequestViewModel>(StatusCodes.Status201Created)
                .Produces(StatusCodes.Status400BadRequest)
                .Accepts<DueDiligenceReportRequestSubmission>("application/json")
                .RequireAuthorization();
        }

        public static async Task<IResult> GetAllAsync(IDueDiligenceReportRequestsService service)
        {
            var requests = await service.GetAllAsync();
            return Results.Ok(requests.Select(ToViewModel));
        }

        public static async Task<IResult> GetByIdAsync(int id, IDueDiligenceReportRequestsService service)
        {
            var item = await service.GetByIdAsync(id);
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        public static async Task<IResult> CreateAsync(
            [FromBody] DueDiligenceReportRequestSubmission submission,
            IDueDiligenceReportRequestsService service)
        {
            try
            {
                var created = await service.CreateAsync(submission);
                return Results.Created($"/duediligence/reportrequests/{created.Id}", ToViewModel(created));
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { ex.Message });
            }
        }

        private static DueDiligenceReportRequestViewModel ToViewModel(DueDiligenceReportRequest item)
            => new()
            {
                Id = item.Id,
                FileName = item.FileName,
                FileType = item.FileType,
                FileSize = item.FileSize,
                FileUrl = item.FileUrl,
                ProjectName = item.ProjectName,
                ProjectNumber = item.ProjectNumber,
                CompanyName = item.CompanyName,
                DrawnBy = item.DrawnBy,
                LogoUrl = item.LogoUrl,
                MapScale = item.MapScale,
                IncludeReport = item.IncludeReport,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy
            };
    }
}
