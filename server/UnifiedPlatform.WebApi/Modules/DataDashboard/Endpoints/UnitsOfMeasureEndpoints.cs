using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Security;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public static class UnitsOfMeasureEndpoints
    {
        public static void AddUnitsOfMeasureEndpoints(this WebApplication app, string rootPath = "/")
        {
            var unitsOfMeasurePath = UrlExtensions.CombineUrlPath(rootPath, "unitsofmeasure");

            app.MapGet(unitsOfMeasurePath, GetAllUnitsOfMeasureAsync)
                .WithName("GetAllUnitsOfMeasure")
                .WithSummary("Get all units of measure")
                .Produces<IEnumerable<UnitsOfMeasureViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(unitsOfMeasurePath, "{id}"), GetUnitsOfMeasureByIdAsync)
                .WithName("GetUnitsOfMeasureById")
                .WithSummary("Get units of measure by ID")
                .Produces<UnitsOfMeasureViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapPost(unitsOfMeasurePath, CreateUnitsOfMeasureAsync)
                .WithName("CreateUnitsOfMeasure")
                .WithSummary("Create a new units of measure")
                .Produces<UnitsOfMeasureViewModel>(StatusCodes.Status201Created)
                .Accepts<UnitsOfMeasureViewModel>("application/json")
                .RequireAdmin();

            app.MapPut(UrlExtensions.CombineUrlPath(unitsOfMeasurePath, "{id}"), UpdateUnitsOfMeasureAsync)
                .WithName("UpdateUnitsOfMeasure")
                .WithSummary("Update an existing units of measure")
                .Produces<UnitsOfMeasureViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<UnitsOfMeasureViewModel>("application/json")
                .RequireAdmin();

            app.MapDelete(UrlExtensions.CombineUrlPath(unitsOfMeasurePath, "{id}"), DeleteUnitsOfMeasureAsync)
                .WithName("DeleteUnitsOfMeasure")
                .WithSummary("Delete a units of measure")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAdmin();
        }

        private static async Task<IResult> GetAllUnitsOfMeasureAsync(IUnitsOfMeasureService unitsOfMeasureService)
        {
            var unitsOfMeasure = await unitsOfMeasureService.GetAllUnitsOfMeasure();
            var viewModels = unitsOfMeasure.Select(ToViewModel);
            return Results.Ok(viewModels);
        }

        private static async Task<IResult> GetUnitsOfMeasureByIdAsync(
            int id,
            IUnitsOfMeasureService unitsOfMeasureService)
        {
            var unitsOfMeasure = await unitsOfMeasureService.GetUnitsOfMeasureById(id);

            if (unitsOfMeasure == null)
                return Results.NotFound();

            return Results.Ok(ToViewModel(unitsOfMeasure));
        }

        private static async Task<IResult> CreateUnitsOfMeasureAsync(
            UnitsOfMeasureViewModel request,
            IUnitsOfMeasureService unitsOfMeasureService)
        {
            var created = await unitsOfMeasureService.CreateUnitsOfMeasure(request);
            var viewModel = ToViewModel(created);
            return Results.Created($"/data-dashboards/unitsofmeasure/{created.Id}", viewModel);
        }

        private static async Task<IResult> UpdateUnitsOfMeasureAsync(
            int id,
            UnitsOfMeasureViewModel request,
            IUnitsOfMeasureService unitsOfMeasureService)
        {
            request.Id = id;
            var updated = await unitsOfMeasureService.UpdateUnitsOfMeasure(request);

            if (updated == null)
                return Results.NotFound();

            return Results.Ok(ToViewModel(updated));
        }

        private static async Task<IResult> DeleteUnitsOfMeasureAsync(
            int id,
            IUnitsOfMeasureService unitsOfMeasureService)
        {
            var deleted = await unitsOfMeasureService.SoftDeleteUnitsOfMeasure(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static UnitsOfMeasureViewModel ToViewModel(DataDashboardUnitsOfMeasure unitsOfMeasure)
        {
            return new UnitsOfMeasureViewModel
            {
                Id = unitsOfMeasure.Id,
                Name = unitsOfMeasure.Name,
                CreatedUtc = unitsOfMeasure.CreatedUtc,
                CreatedBy = unitsOfMeasure.CreatedBy,
                ModifiedUtc = unitsOfMeasure.ModifiedUtc,
                ModifiedBy = unitsOfMeasure.ModifiedBy
            };
        }
    }
}
