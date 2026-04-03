using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Security;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public static class ChartsEndpoints
    {
        public static void AddChartsEndpoints(this WebApplication app, string rootPath = "/")
        {
            var path = UrlExtensions.CombineUrlPath(rootPath, "charts");

            app.MapGet(path, GetAllAsync)
                .WithName("GetAllCharts")
                .Produces<IEnumerable<ChartViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "{id}"), GetByIdAsync)
                .WithName("GetChartById")
                .Produces<ChartViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "dashboard/{dashboardId}"), GetChartsByDashboardAsync)
                .WithName("GetChartsByDashboard")
                .Produces<IEnumerable<ChartViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "section/{sectionId}"), GetChartsBySectionAsync)
                .WithName("GetChartsBySection")
                .Produces<IEnumerable<ChartViewModel>>(StatusCodes.Status200OK);

            app.MapPost(path, CreateAsync)
                .WithName("CreateChart")
                .Produces<ChartViewModel>(StatusCodes.Status201Created)
                .Accepts<ChartViewModel>("application/json")
                .RequireAdmin();

            app.MapPut(UrlExtensions.CombineUrlPath(path, "{id}"), UpdateAsync)
                .WithName("UpdateChart")
                .Produces<ChartViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<ChartViewModel>("application/json")
                .RequireAdmin();

            app.MapDelete(UrlExtensions.CombineUrlPath(path, "{id}"), DeleteAsync)
                .WithName("DeleteChart")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAdmin();
        }

        private static async Task<IResult> GetAllAsync(bool? includeInactive, IChartsService service, HttpContext context)
        {
            var includeInactiveValue = includeInactive ?? false;

            if (includeInactiveValue && !DataDashboardSecurity.IsAdmin(context))
            {
                return Results.Forbid();
            }

            var charts = await service.GetAllCharts(includeInactiveValue);
            return Results.Ok(charts.Select(ToViewModel));
        }

        private static async Task<IResult> GetByIdAsync(int id, bool? includeInactive, IChartsService service, HttpContext context)
        {
            var includeInactiveValue = includeInactive ?? false;

            if (includeInactiveValue && !DataDashboardSecurity.IsAdmin(context))
            {
                return Results.Forbid();
            }

            var item = await service.GetChartById(id, includeInactiveValue);
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        private static async Task<IResult> GetChartsByDashboardAsync(int dashboardId, bool? includeInactive, IChartsService service, HttpContext context)
        {
            var includeInactiveValue = includeInactive ?? false;

            if (includeInactiveValue && !DataDashboardSecurity.IsAdmin(context))
            {
                return Results.Forbid();
            }

            var charts = await service.GetChartsByDashboard(dashboardId, includeInactiveValue);
            return Results.Ok(charts.Select(ToViewModel));
        }

        private static async Task<IResult> GetChartsBySectionAsync(int sectionId, bool? includeInactive, IChartsService service, HttpContext context)
        {
            var includeInactiveValue = includeInactive ?? false;

            if (includeInactiveValue && !DataDashboardSecurity.IsAdmin(context))
            {
                return Results.Forbid();
            }

            var charts = await service.GetChartsBySection(sectionId, includeInactiveValue);
            return Results.Ok(charts.Select(ToViewModel));
        }

        private static async Task<IResult> CreateAsync(ChartViewModel request, IChartsService service)
        {
            var created = await service.CreateChart(request);
            return Results.Created($"/data-dashboards/charts/{created.Id}", ToViewModel(created));
        }

        private static async Task<IResult> UpdateAsync(int id, ChartViewModel request, IChartsService service)
        {
            request.Id = id;
            var updated = await service.UpdateChart(request);
            return updated == null ? Results.NotFound() : Results.Ok(ToViewModel(updated));
        }

        private static async Task<IResult> DeleteAsync(int id, IChartsService service)
        {
            var deleted = await service.SoftDeleteChart(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static ChartViewModel ToViewModel(DataDashboardChart item) =>
            new()
            {
                Id = item.Id,
                DashboardId = item.DashboardId,
                ChartTypeId = item.ChartTypeId,
                SectionId = item.SectionId,
                Title = item.Title,
                Description = item.Description,
                DisplayOrder = item.DisplayOrder,
                RefreshIntervalSeconds = item.RefreshIntervalSeconds,
                IsActive = item.IsActive,
                ColumnSpan = item.ColumnSpan,
                ColumnOffset = item.ColumnOffset,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy,
                Content = item.Content,
                ConfigurationJson = item.ConfigurationJson
            };
    }
}
