using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Security;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public static class DateOptionsEndpoints
    {
        public static void AddDateOptionsEndpoints(this WebApplication app, string rootPath = "/")
        {
            var path = UrlExtensions.CombineUrlPath(rootPath, "dateoptions");

            app.MapGet(UrlExtensions.CombineUrlPath(path, "dashboard/{dashboardId}"), GetByDashboardAsync)
                .WithName("GetDateOptionsByDashboard")
                .Produces<IEnumerable<DateOptionViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "section/{sectionId}"), GetBySectionAsync)
                .WithName("GetDateOptionsBySection")
                .Produces<IEnumerable<DateOptionViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "{id}"), GetByIdAsync)
                .WithName("GetDateOptionById")
                .Produces<DateOptionViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapPost(path, CreateAsync)
                .WithName("CreateDateOption")
                .Produces<DateOptionViewModel>(StatusCodes.Status201Created)
                .Accepts<DateOptionViewModel>("application/json")
                .RequireAdmin();

            app.MapPut(UrlExtensions.CombineUrlPath(path, "{id}"), UpdateAsync)
                .WithName("UpdateDateOption")
                .Produces<DateOptionViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<DateOptionViewModel>("application/json")
                .RequireAdmin();

            app.MapDelete(UrlExtensions.CombineUrlPath(path, "{id}"), DeleteAsync)
                .WithName("DeleteDateOption")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAdmin();
        }

        private static async Task<IResult> GetByDashboardAsync(int dashboardId, IDateOptionsService service)
        {
            var items = await service.GetByDashboard(dashboardId);
            return Results.Ok(items.Select(ToViewModel));
        }

        private static async Task<IResult> GetBySectionAsync(int sectionId, IDateOptionsService service)
        {
            var items = await service.GetBySection(sectionId);
            return Results.Ok(items.Select(ToViewModel));
        }

        private static async Task<IResult> GetByIdAsync(int id, IDateOptionsService service)
        {
            var item = await service.GetById(id);
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        private static async Task<IResult> CreateAsync(DateOptionViewModel request, IDateOptionsService service)
        {
            var created = await service.Create(request);
            return Results.Created($"/data-dashboards/dateoptions/{created.Id}", ToViewModel(created));
        }

        private static async Task<IResult> UpdateAsync(int id, DateOptionViewModel request, IDateOptionsService service)
        {
            request.Id = id;
            var updated = await service.Update(request);
            return updated == null ? Results.NotFound() : Results.Ok(ToViewModel(updated));
        }

        private static async Task<IResult> DeleteAsync(int id, IDateOptionsService service)
        {
            var deleted = await service.SoftDelete(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static DateOptionViewModel ToViewModel(DataDashboardDateOption item) =>
            new()
            {
                Id = item.Id,
                DashboardId = item.DashboardId,
                SectionId = item.SectionId,
                Label = item.Label,
                DateRangeType = item.DateRangeType,
                RelativeCode = item.RelativeCode,
                Year = item.Year,
                Month = item.Month,
                Quarter = item.Quarter,
                CustomStartDate = item.CustomStartDate,
                CustomEndDate = item.CustomEndDate,
                DisplayOrder = item.DisplayOrder,
                IsDefault = item.IsDefault,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy
            };
    }
}
