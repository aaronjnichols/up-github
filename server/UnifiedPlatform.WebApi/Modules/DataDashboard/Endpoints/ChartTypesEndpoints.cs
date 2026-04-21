using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Security;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public static class ChartTypesEndpoints
    {
        public static void AddChartTypesEndpoints(this WebApplication app, string rootPath = "/")
        {
            var path = UrlExtensions.CombineUrlPath(rootPath, "charttypes");

            app.MapGet(path, GetAllAsync).WithName("GetAllChartTypes").WithSummary("Get all chart types")
                .Produces<IEnumerable<ChartTypeViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "{id}"), GetByIdAsync).WithName("GetChartTypeById")
                .WithSummary("Get chart type by ID").Produces<ChartTypeViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapPost(path, CreateAsync).WithName("CreateChartType").WithSummary("Create a new chart type")
                .Produces<ChartTypeViewModel>(StatusCodes.Status201Created).Accepts<ChartTypeViewModel>("application/json")
                .RequireAdmin();

            app.MapPut(UrlExtensions.CombineUrlPath(path, "{id}"), UpdateAsync).WithName("UpdateChartType")
                .WithSummary("Update an existing chart type").Produces<ChartTypeViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound).Accepts<ChartTypeViewModel>("application/json")
                .RequireAdmin();

            app.MapDelete(UrlExtensions.CombineUrlPath(path, "{id}"), DeleteAsync).WithName("DeleteChartType")
                .WithSummary("Delete a chart type").Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAdmin();
        }

        private static async Task<IResult> GetAllAsync(IChartTypesService service)
        {
            var items = await service.GetAllChartTypes();
            return Results.Ok(items.Select(ToViewModel));
        }

        private static async Task<IResult> GetByIdAsync(int id, IChartTypesService service)
        {
            var item = await service.GetChartTypeById(id);
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        private static async Task<IResult> CreateAsync(ChartTypeViewModel request, IChartTypesService service)
        {
            var created = await service.CreateChartType(request);
            return Results.Created($"/data-dashboards/charttypes/{created.Id}", ToViewModel(created));
        }

        private static async Task<IResult> UpdateAsync(int id, ChartTypeViewModel request, IChartTypesService service)
        {
            request.Id = id;
            var updated = await service.UpdateChartType(request);
            return updated == null ? Results.NotFound() : Results.Ok(ToViewModel(updated));
        }

        private static async Task<IResult> DeleteAsync(int id, IChartTypesService service)
        {
            var deleted = await service.SoftDeleteChartType(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static ChartTypeViewModel ToViewModel(DataDashboardChartType item) =>
            new()
            {
                Id = item.Id,
                Code = item.Code,
                Name = item.Name,
                Description = item.Description,
                IsActive = item.IsActive,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy
            };
    }
}
