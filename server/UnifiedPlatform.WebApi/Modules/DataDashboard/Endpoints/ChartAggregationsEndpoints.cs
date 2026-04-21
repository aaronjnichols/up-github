using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Security;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public static class ChartAggregationsEndpoints
    {
        public static void AddChartAggregationsEndpoints(this WebApplication app, string rootPath = "/")
        {
            var path = UrlExtensions.CombineUrlPath(rootPath, "chartaggregations");

            app.MapGet(path, GetAllAsync)
                .WithName("GetAllChartAggregations")
                .Produces<IEnumerable<ChartAggregationViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "{id}"), GetByIdAsync)
                .WithName("GetChartAggregationById")
                .Produces<ChartAggregationViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "chart/{chartId}"), GetChartAggregationByChartAsync)
                .WithName("GetChartAggregationByChart")
                .Produces<ChartAggregationViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapPost(path, CreateAsync)
                .WithName("CreateChartAggregation")
                .Produces<ChartAggregationViewModel>(StatusCodes.Status201Created)
                .Accepts<ChartAggregationViewModel>("application/json")
                .RequireAdmin();

            app.MapPut(UrlExtensions.CombineUrlPath(path, "{id}"), UpdateAsync)
                .WithName("UpdateChartAggregation")
                .Produces<ChartAggregationViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<ChartAggregationViewModel>("application/json")
                .RequireAdmin();

            app.MapDelete(UrlExtensions.CombineUrlPath(path, "{id}"), DeleteAsync)
                .WithName("DeleteChartAggregation")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAdmin();
        }

        private static async Task<IResult> GetAllAsync(string? applicationCode, IChartAggregationsService service)
        {
            var aggregations = await service.GetAllChartAggregations(applicationCode);
            return Results.Ok(aggregations.Select(ToViewModel));
        }

        private static async Task<IResult> GetByIdAsync(int id, IChartAggregationsService service)
        {
            var item = await service.GetChartAggregationById(id);
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        private static async Task<IResult> GetChartAggregationByChartAsync(int chartId, IChartAggregationsService service)
        {
            var item = await service.GetChartAggregationByChart(chartId);
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        private static async Task<IResult> CreateAsync(ChartAggregationViewModel request, IChartAggregationsService service)
        {
            var created = await service.CreateChartAggregation(request);
            return Results.Created($"/data-dashboards/chartaggregations/{created.Id}", ToViewModel(created));
        }

        private static async Task<IResult> UpdateAsync(int id, ChartAggregationViewModel request, IChartAggregationsService service)
        {
            request.Id = id;
            var updated = await service.UpdateChartAggregation(request);
            return updated == null ? Results.NotFound() : Results.Ok(ToViewModel(updated));
        }

        private static async Task<IResult> DeleteAsync(int id, IChartAggregationsService service)
        {
            var deleted = await service.SoftDeleteChartAggregation(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static ChartAggregationViewModel ToViewModel(DataDashboardChartAggregation item) =>
            new()
            {
                Id = item.Id,
                ChartId = item.ChartId,
                AggregationType = item.AggregationType,
                GroupByInterval = item.GroupByInterval,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy
            };
    }
}
