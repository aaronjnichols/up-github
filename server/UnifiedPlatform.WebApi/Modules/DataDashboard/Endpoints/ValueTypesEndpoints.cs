using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Security;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public static class ValueTypesEndpoints
    {
        public static void AddValueTypesEndpoints(this WebApplication app, string rootPath = "/")
        {
            var valueTypesPath = UrlExtensions.CombineUrlPath(rootPath, "valuetypes");

            app.MapGet(valueTypesPath, GetAllValueTypesAsync)
                .WithName("GetAllValueTypes")
                .WithSummary("Get all value types")
                .Produces<IEnumerable<ValueTypeViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(valueTypesPath, "{id}"), GetValueTypeByIdAsync)
                .WithName("GetValueTypeById")
                .WithSummary("Get value type by ID")
                .Produces<ValueTypeViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapPost(valueTypesPath, CreateValueTypeAsync)
                .WithName("CreateValueType")
                .WithSummary("Create a new value type")
                .Produces<ValueTypeViewModel>(StatusCodes.Status201Created)
                .Accepts<ValueTypeViewModel>("application/json")
                .RequireAdmin();

            app.MapPut(UrlExtensions.CombineUrlPath(valueTypesPath, "{id}"), UpdateValueTypeAsync)
                .WithName("UpdateValueType")
                .WithSummary("Update an existing value type")
                .Produces<ValueTypeViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<ValueTypeViewModel>("application/json")
                .RequireAdmin();

            app.MapDelete(UrlExtensions.CombineUrlPath(valueTypesPath, "{id}"), DeleteValueTypeAsync)
                .WithName("DeleteValueType")
                .WithSummary("Delete a value type")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAdmin();
        }

        private static async Task<IResult> GetAllValueTypesAsync(IValueTypesService valueTypesService)
        {
            var valueTypes = await valueTypesService.GetAllValueTypes();
            var viewModels = valueTypes.Select(ToViewModel);
            return Results.Ok(viewModels);
        }

        private static async Task<IResult> GetValueTypeByIdAsync(
            int id,
            IValueTypesService valueTypesService)
        {
            var valueType = await valueTypesService.GetValueTypeById(id);

            if (valueType == null)
                return Results.NotFound();

            return Results.Ok(ToViewModel(valueType));
        }

        private static async Task<IResult> CreateValueTypeAsync(
            ValueTypeViewModel request,
            IValueTypesService valueTypesService)
        {
            var created = await valueTypesService.CreateValueType(request);
            var viewModel = ToViewModel(created);
            return Results.Created($"/data-dashboards/valuetypes/{created.Id}", viewModel);
        }

        private static async Task<IResult> UpdateValueTypeAsync(
            int id,
            ValueTypeViewModel request,
            IValueTypesService valueTypesService)
        {
            request.Id = id;
            var updated = await valueTypesService.UpdateValueType(request);

            if (updated == null)
                return Results.NotFound();

            return Results.Ok(ToViewModel(updated));
        }

        private static async Task<IResult> DeleteValueTypeAsync(
            int id,
            IValueTypesService valueTypesService)
        {
            var deleted = await valueTypesService.SoftDeleteValueType(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static ValueTypeViewModel ToViewModel(DataDashboardValueType valueType)
        {
            return new ValueTypeViewModel
            {
                Id = valueType.Id,
                TypeCode = valueType.TypeCode,
                TypeName = valueType.TypeName,
                CreatedUtc = valueType.CreatedUtc,
                CreatedBy = valueType.CreatedBy,
                ModifiedUtc = valueType.ModifiedUtc,
                ModifiedBy = valueType.ModifiedBy
            };
        }
    }
}

