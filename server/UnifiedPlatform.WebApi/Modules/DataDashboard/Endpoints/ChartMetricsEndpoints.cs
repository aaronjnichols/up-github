using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Security;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public static class ChartMetricsEndpoints
    {
        public static void AddChartMetricsEndpoints(this WebApplication app, string rootPath = "/")
        {
            var path = UrlExtensions.CombineUrlPath(rootPath, "chartmetrics");

            app.MapGet(path, GetAllAsync)
                .WithName("GetAllChartMetrics")
                .Produces<IEnumerable<ChartMetricViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "{id}"), GetByIdAsync)
                .WithName("GetChartMetricById")
                .Produces<ChartMetricViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "chart/{chartId}"), GetChartMetricsByChartAsync)
                .WithName("GetChartMetricsByChart")
                .Produces<IEnumerable<ChartMetricViewModel>>(StatusCodes.Status200OK);

            app.MapPost(path, CreateAsync)
                .WithName("CreateChartMetric")
                .Produces<ChartMetricViewModel>(StatusCodes.Status201Created)
                .Accepts<ChartMetricViewModel>("application/json")
                .RequireAdmin();

            app.MapPut(UrlExtensions.CombineUrlPath(path, "{id}"), UpdateAsync)
                .WithName("UpdateChartMetric")
                .Produces<ChartMetricViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<ChartMetricViewModel>("application/json")
                .RequireAdmin();

            app.MapDelete(UrlExtensions.CombineUrlPath(path, "{id}"), DeleteAsync)
                .WithName("DeleteChartMetric")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAdmin();
        }

        private static async Task<IResult> GetAllAsync(IChartMetricsService service)
        {
            var chartMetrics = await service.GetAllChartMetrics();
            return Results.Ok(chartMetrics.Select(ToViewModel));
        }

        private static async Task<IResult> GetByIdAsync(int id, IChartMetricsService service)
        {
            var item = await service.GetChartMetricById(id);
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        private static async Task<IResult> GetChartMetricsByChartAsync(int chartId, IChartMetricsService service)
        {
            var items = await service.GetChartMetricsByChart(chartId);
            return Results.Ok(items.Select(ToViewModel));
        }

        private static async Task<IResult> CreateAsync(ChartMetricViewModel request, IChartMetricsService service)
        {
            var created = await service.CreateChartMetric(request);
            return Results.Created($"/data-dashboards/chartmetrics/{created.Id}", ToViewModel(created));
        }

        private static async Task<IResult> UpdateAsync(int id, ChartMetricViewModel request, IChartMetricsService service)
        {
            request.Id = id;
            var updated = await service.UpdateChartMetric(request);
            return updated == null ? Results.NotFound() : Results.Ok(ToViewModel(updated));
        }

        private static async Task<IResult> DeleteAsync(int id, IChartMetricsService service)
        {
            var deleted = await service.SoftDeleteChartMetric(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static ChartMetricViewModel ToViewModel(DataDashboardChartMetric item) =>
            new()
            {
                Id = item.Id,
                ChartId = item.ChartId,
                MetricId = item.MetricId,
                DisplayOrder = item.DisplayOrder,
                IsVisibleByDefault = item.IsVisibleByDefault,
                Color = item.Color,
                ChartType = item.ChartType,
                YAxisId = item.YAxisId,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy
            };
    }
}
