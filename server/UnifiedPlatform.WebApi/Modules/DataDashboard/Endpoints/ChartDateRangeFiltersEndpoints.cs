using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Security;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public static class ChartDateRangeFiltersEndpoints
    {
        public static void AddChartDateRangeFiltersEndpoints(this WebApplication app, string rootPath = "/")
        {
            var path = UrlExtensions.CombineUrlPath(rootPath, "chartdaterangefilters");

            app.MapGet(path, GetAllAsync)
                .WithName("GetAllChartDateRangeFilters")
                .Produces<IEnumerable<ChartDateRangeFilterViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "{id}"), GetByIdAsync)
                .WithName("GetChartDateRangeFilterById")
                .Produces<ChartDateRangeFilterViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "chart/{chartId}"), GetChartDateRangeFilterByChartAsync)
                .WithName("GetChartDateRangeFilterByChart")
                .Produces<ChartDateRangeFilterViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapPost(path, CreateAsync)
                .WithName("CreateChartDateRangeFilter")
                .Produces<ChartDateRangeFilterViewModel>(StatusCodes.Status201Created)
                .Accepts<ChartDateRangeFilterViewModel>("application/json")
                .RequireAdmin();

            app.MapPut(UrlExtensions.CombineUrlPath(path, "{id}"), UpdateAsync)
                .WithName("UpdateChartDateRangeFilter")
                .Produces<ChartDateRangeFilterViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<ChartDateRangeFilterViewModel>("application/json")
                .RequireAdmin();

            app.MapDelete(UrlExtensions.CombineUrlPath(path, "{id}"), DeleteAsync)
                .WithName("DeleteChartDateRangeFilter")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAdmin();
        }

        private static async Task<IResult> GetAllAsync(IChartDateRangeFiltersService service)
        {
            var filters = await service.GetAllChartDateRangeFilters();
            return Results.Ok(filters.Select(ToViewModel));
        }

        private static async Task<IResult> GetByIdAsync(int id, IChartDateRangeFiltersService service)
        {
            var item = await service.GetChartDateRangeFilterById(id);
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        private static async Task<IResult> GetChartDateRangeFilterByChartAsync(int chartId, IChartDateRangeFiltersService service)
        {
            var item = await service.GetChartDateRangeFilterByChart(chartId);
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        private static async Task<IResult> CreateAsync(ChartDateRangeFilterViewModel request, IChartDateRangeFiltersService service)
        {
            var created = await service.CreateChartDateRangeFilter(request);
            return Results.Created($"/data-dashboards/chartdaterangefilters/{created.Id}", ToViewModel(created));
        }

        private static async Task<IResult> UpdateAsync(int id, ChartDateRangeFilterViewModel request, IChartDateRangeFiltersService service)
        {
            request.Id = id;
            var updated = await service.UpdateChartDateRangeFilter(request);
            return updated == null ? Results.NotFound() : Results.Ok(ToViewModel(updated));
        }

        private static async Task<IResult> DeleteAsync(int id, IChartDateRangeFiltersService service)
        {
            var deleted = await service.SoftDeleteChartDateRangeFilter(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static ChartDateRangeFilterViewModel ToViewModel(DataDashboardChartDateRangeFilter item) =>
            new()
            {
                Id = item.Id,
                ChartId = item.ChartId,
                StartDateUtc = item.StartDateUtc,
                EndDateUtc = item.EndDateUtc,
                UseRelativeRange = item.UseRelativeRange,
                RelativeDays = item.RelativeDays,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy
            };
    }
}
