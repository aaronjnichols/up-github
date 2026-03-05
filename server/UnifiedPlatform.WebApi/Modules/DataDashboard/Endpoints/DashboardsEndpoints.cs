using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Middleware;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public static class DashboardsEndpoints
    {
        private const string AdminClaim = "ESGDASHBOARD_ADMIN";

        public static void AddDashboardsEndpoints(this WebApplication app, string rootPath = "/")
        {
            var path = UrlExtensions.CombineUrlPath(rootPath, "dashboards");

            app.MapGet(path, GetAllAsync).WithName("GetAllDashboards").WithSummary("Get all dashboards")
                .Produces<IEnumerable<DashboardViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "{id}"), GetByIdAsync).WithName("GetDashboardById")
                .WithSummary("Get dashboard by ID").Produces<DashboardViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapPost(path, CreateAsync).WithName("CreateDashboard").WithSummary("Create a new dashboard")
                .Produces<DashboardViewModel>(StatusCodes.Status201Created).Accepts<DashboardViewModel>("application/json");

            app.MapPut(UrlExtensions.CombineUrlPath(path, "{id}"), UpdateAsync).WithName("UpdateDashboard")
                .WithSummary("Update an existing dashboard").Produces<DashboardViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound).Accepts<DashboardViewModel>("application/json");

            app.MapDelete(UrlExtensions.CombineUrlPath(path, "{id}"), DeleteAsync).WithName("DeleteDashboard")
                .WithSummary("Delete a dashboard").Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound);
        }

        private static async Task<IResult> GetAllAsync(string? applicationCode, bool? includePrivate, IDashboardsService service, HttpContext context)
        {
            var includePrivateValue = includePrivate ?? false;

            if (includePrivateValue && !IsAdmin(context))
            {
                return Results.Forbid();
            }

            var items = await service.GetAllDashboards(applicationCode);
            if (!includePrivateValue)
            {
                items = items.Where(d => d.IsPublic).ToList();
            }
            return Results.Ok(items.Select(ToViewModel));
        }

        private static async Task<IResult> GetByIdAsync(int id, bool? includePrivate, IDashboardsService service, HttpContext context)
        {
            var includePrivateValue = includePrivate ?? false;

            if (includePrivateValue && !IsAdmin(context))
            {
                return Results.Forbid();
            }

            var item = await service.GetDashboardById(id);
            if (item is not null && !item.IsPublic && !includePrivateValue)
            {
                return Results.NotFound();
            }
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        private static async Task<IResult> CreateAsync(DashboardViewModel request, IDashboardsService service)
        {
            var created = await service.CreateDashboard(request);
            return Results.Created($"/data-dashboards/dashboards/{created.Id}", ToViewModel(created));
        }

        private static async Task<IResult> UpdateAsync(int id, DashboardViewModel request, IDashboardsService service)
        {
            request.Id = id;
            var updated = await service.UpdateDashboard(request);
            return updated == null ? Results.NotFound() : Results.Ok(ToViewModel(updated));
        }

        private static async Task<IResult> DeleteAsync(int id, IDashboardsService service)
        {
            var deleted = await service.SoftDeleteDashboard(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static DashboardViewModel ToViewModel(DataDashboardDashboard item) =>
            new()
            {
                Id = item.Id,
                ApplicationCode = item.ApplicationCode,
                Name = item.Name,
                Description = item.Description,
                IsPublic = item.IsPublic,
                ShowDateRangePicker = item.ShowDateRangePicker,

                DisplayOrder = item.DisplayOrder,
                ColumnCount = item.ColumnCount,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy
            };

        private static bool IsAdmin(HttpContext context)
        {
            if (!context.Items.TryGetValue(ClaimsMiddleware.HttpContextClaimsKey, out var claimsValue))
            {
                return false;
            }

            if (claimsValue is not IEnumerable<string> claims)
            {
                return false;
            }

            return claims.Any(c => c.Equals(AdminClaim, StringComparison.OrdinalIgnoreCase));
        }
    }
}
