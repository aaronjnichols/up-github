using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Security;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public static class MetricsEndpoints
    {
        public static void AddMetricsEndpoints(this WebApplication app, string rootPath = "/")
        {
            var metricsPath = UrlExtensions.CombineUrlPath(rootPath, "metrics");

            app.MapGet(metricsPath, GetAllMetricsAsync)
                .WithName("GetAllMetrics")
                .WithSummary("Get all metrics")
                .Produces<IEnumerable<MetricViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(metricsPath, "{id}"), GetMetricByIdAsync)
                .WithName("GetMetricById")
                .WithSummary("Get metric by ID")
                .Produces<MetricViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapPost(metricsPath, CreateMetricAsync)
                .WithName("CreateMetric")
                .WithSummary("Create a new metric")
                .Produces<MetricViewModel>(StatusCodes.Status201Created)
                .Accepts<MetricViewModel>("application/json")
                .RequireAdmin();

            app.MapPut(UrlExtensions.CombineUrlPath(metricsPath, "{id}"), UpdateMetricAsync)
                .WithName("UpdateMetric")
                .WithSummary("Update an existing metric")
                .Produces<MetricViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<MetricViewModel>("application/json")
                .RequireAdmin();

            app.MapDelete(UrlExtensions.CombineUrlPath(metricsPath, "{id}"), DeleteMetricAsync)
                .WithName("DeleteMetric")
                .WithSummary("Delete a metric")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAdmin();
        }

        private static async Task<IResult> GetAllMetricsAsync(string? applicationCode, IMetricsService metricsService)
        {
            var metrics = await metricsService.GetAllMetrics(applicationCode);
            var viewModels = metrics.Select(ToViewModel);
            return Results.Ok(viewModels);
        }

        private static async Task<IResult> GetMetricByIdAsync(
            int id,
            IMetricsService metricsService)
        {
            var metric = await metricsService.GetMetricById(id);

            if (metric == null)
                return Results.NotFound();

            return Results.Ok(ToViewModel(metric));
        }

        private static async Task<IResult> CreateMetricAsync(
            MetricViewModel request,
            IMetricsService metricsService)
        {
            var created = await metricsService.CreateMetric(request);
            var viewModel = ToViewModel(created);
            return Results.Created($"/data-dashboards/metrics/{created.Id}", viewModel);
        }

        private static async Task<IResult> UpdateMetricAsync(
            int id,
            MetricViewModel request,
            IMetricsService metricsService)
        {
            request.Id = id;
            var updated = await metricsService.UpdateMetric(request);

            if (updated == null)
                return Results.NotFound();

            return Results.Ok(ToViewModel(updated));
        }

        private static async Task<IResult> DeleteMetricAsync(
            int id,
            IMetricsService metricsService)
        {
            var deleted = await metricsService.SoftDeleteMetric(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static MetricViewModel ToViewModel(DataDashboardMetric metric)
        {
            return new MetricViewModel
            {
                Id = metric.Id,
                CategoryId = metric.CategoryId,
                Name = metric.Name,
                DataType = metric.DataType,
                UnitOfMeasureId = metric.UnitOfMeasureId,
                CreatedUtc = metric.CreatedUtc,
                CreatedBy = metric.CreatedBy,
                ModifiedUtc = metric.ModifiedUtc,
                ModifiedBy = metric.ModifiedBy
            };
        }
    }
}

