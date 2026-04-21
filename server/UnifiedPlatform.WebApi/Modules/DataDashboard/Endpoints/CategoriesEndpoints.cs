using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Security;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public static class CategoriesEndpoints
    {
        public static void AddCategoriesEndpoints(this WebApplication app, string rootPath = "/")
        {
            var categoriesPath = UrlExtensions.CombineUrlPath(rootPath, "categories");

            app.MapGet(categoriesPath, GetAllCategoriesAsync)
                .WithName("GetAllCategories")
                .WithSummary("Get all categories")
                .Produces<IEnumerable<CategoryViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(categoriesPath, "{id}"), GetCategoryByIdAsync)
                .WithName("GetCategoryById")
                .WithSummary("Get category by ID")
                .Produces<CategoryViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapPost(categoriesPath, CreateCategoryAsync)
                .WithName("CreateCategory")
                .WithSummary("Create a new category")
                .Produces<CategoryViewModel>(StatusCodes.Status201Created)
                .Accepts<CategoryViewModel>("application/json")
                .RequireAdmin();

            app.MapPut(UrlExtensions.CombineUrlPath(categoriesPath, "{id}"), UpdateCategoryAsync)
                .WithName("UpdateCategory")
                .WithSummary("Update an existing category")
                .Produces<CategoryViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<CategoryViewModel>("application/json")
                .RequireAdmin();

            app.MapDelete(UrlExtensions.CombineUrlPath(categoriesPath, "{id}"), DeleteCategoryAsync)
                .WithName("DeleteCategory")
                .WithSummary("Delete a category")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAdmin();
        }

        private static async Task<IResult> GetAllCategoriesAsync(
            string? applicationCode,
            ICategoriesService categoriesService)
        {
            var categories = await categoriesService.GetAllCategories(applicationCode);
            var viewModels = categories.Select(ToViewModel);
            return Results.Ok(viewModels);
        }

        private static async Task<IResult> GetCategoryByIdAsync(
            int id,
            ICategoriesService categoriesService)
        {
            var category = await categoriesService.GetCategoryById(id);

            if (category == null)
                return Results.NotFound();

            return Results.Ok(ToViewModel(category));
        }

        private static async Task<IResult> CreateCategoryAsync(
            CategoryViewModel request,
            ICategoriesService categoriesService)
        {
            var created = await categoriesService.CreateCategory(request);
            var viewModel = ToViewModel(created);
            return Results.Created(UrlExtensions.CombineUrlPath("/data-dashboards/categories", created.Id.ToString()), viewModel);
        }

        private static async Task<IResult> UpdateCategoryAsync(
            int id,
            CategoryViewModel request,
            ICategoriesService categoriesService)
        {
            request.Id = id;
            var updated = await categoriesService.UpdateCategory(request);

            if (updated == null)
                return Results.NotFound();

            return Results.Ok(ToViewModel(updated));
        }

        private static async Task<IResult> DeleteCategoryAsync(
            int id,
            ICategoriesService categoriesService)
        {
            var deleted = await categoriesService.SoftDeleteCategory(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static CategoryViewModel ToViewModel(DataDashboardCategory category)
        {
            return new CategoryViewModel
            {
                Id = category.Id,
                ApplicationCode = category.ApplicationCode,
                Name = category.Name,
                CreatedUtc = category.CreatedUtc,
                CreatedBy = category.CreatedBy,
                ModifiedUtc = category.ModifiedUtc,
                ModifiedBy = category.ModifiedBy
            };
        }
    }
}
