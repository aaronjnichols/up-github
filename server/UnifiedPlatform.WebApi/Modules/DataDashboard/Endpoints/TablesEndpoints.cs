using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Security;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public static class TablesEndpoints
    {
        public static void AddTablesEndpoints(this WebApplication app, string rootPath = "/")
        {
            var path = UrlExtensions.CombineUrlPath(rootPath, "tables");

            app.MapGet(path, GetAllAsync)
                .WithName("GetAllTables")
                .Produces<IEnumerable<TableViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "{id}"), GetByIdAsync)
                .WithName("GetTableById")
                .Produces<TableViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "dashboard/{dashboardId}"), GetTablesByDashboardAsync)
                .WithName("GetTablesByDashboard")
                .Produces<IEnumerable<TableViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "section/{sectionId}"), GetTablesBySectionAsync)
                .WithName("GetTablesBySection")
                .Produces<IEnumerable<TableViewModel>>(StatusCodes.Status200OK);

            app.MapPost(path, CreateAsync)
                .WithName("CreateTable")
                .Produces<TableViewModel>(StatusCodes.Status201Created)
                .Accepts<TableBindingModel>("application/json")
                .RequireAdmin();

            app.MapPut(UrlExtensions.CombineUrlPath(path, "{id}"), UpdateAsync)
                .WithName("UpdateTable")
                .Produces<TableViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<TableBindingModel>("application/json")
                .RequireAdmin();

            app.MapDelete(UrlExtensions.CombineUrlPath(path, "{id}"), DeleteAsync)
                .WithName("DeleteTable")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAdmin();

            app.MapPost(UrlExtensions.CombineUrlPath(path, "{id}/duplicate"), DuplicateAsync)
                .WithName("DuplicateTable")
                .Produces<TableViewModel>(StatusCodes.Status201Created)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAdmin();
        }

        private static async Task<IResult> GetAllAsync(bool? includeInactive, ITablesService service, HttpContext context)
        {
            var includeInactiveValue = includeInactive ?? false;

            if (includeInactiveValue && !DataDashboardSecurity.IsAdmin(context))
            {
                return Results.Forbid();
            }

            var tables = await service.GetAllTables(includeInactiveValue);
            return Results.Ok(tables.Select(ToViewModel));
        }

        private static async Task<IResult> GetByIdAsync(int id, bool? includeInactive, ITablesService service, HttpContext context)
        {
            var includeInactiveValue = includeInactive ?? false;

            if (includeInactiveValue && !DataDashboardSecurity.IsAdmin(context))
            {
                return Results.Forbid();
            }

            var item = await service.GetTableById(id, includeInactiveValue);
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        private static async Task<IResult> GetTablesByDashboardAsync(int dashboardId, bool? includeInactive, ITablesService service, HttpContext context)
        {
            var includeInactiveValue = includeInactive ?? false;

            if (includeInactiveValue && !DataDashboardSecurity.IsAdmin(context))
            {
                return Results.Forbid();
            }

            var tables = await service.GetTablesByDashboard(dashboardId, includeInactiveValue);
            return Results.Ok(tables.Select(ToViewModel));
        }

        private static async Task<IResult> GetTablesBySectionAsync(int sectionId, bool? includeInactive, ITablesService service, HttpContext context)
        {
            var includeInactiveValue = includeInactive ?? false;

            if (includeInactiveValue && !DataDashboardSecurity.IsAdmin(context))
            {
                return Results.Forbid();
            }

            var tables = await service.GetTablesBySection(sectionId, includeInactiveValue);
            return Results.Ok(tables.Select(ToViewModel));
        }

        private static async Task<IResult> CreateAsync(TableBindingModel request, ITablesService service)
        {
            var created = await service.CreateTable(request);
            return Results.Created($"/data-dashboards/tables/{created.Id}", ToViewModel(created));
        }

        private static async Task<IResult> UpdateAsync(int id, TableBindingModel request, ITablesService service)
        {
            request.Id = id;
            var updated = await service.UpdateTable(request);
            return updated == null ? Results.NotFound() : Results.Ok(ToViewModel(updated));
        }

        private static async Task<IResult> DeleteAsync(int id, ITablesService service)
        {
            var deleted = await service.SoftDeleteTable(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static async Task<IResult> DuplicateAsync(int id, ITablesService service)
        {
            var duplicated = await service.DuplicateTable(id);
            return duplicated == null
                ? Results.NotFound()
                : Results.Created($"/data-dashboards/tables/{duplicated.Id}", ToViewModel(duplicated));
        }

        public static TableViewModel ToViewModel(DataDashboardTable item) =>
            new()
            {
                Id = item.Id,
                DashboardId = item.DashboardId,
                SectionId = item.SectionId,
                MetricId = item.MetricId,
                Title = item.Title,
                Description = item.Description,
                DisplayOrder = item.DisplayOrder,
                IsActive = item.IsActive,
                ColumnSpan = item.ColumnSpan,
                ColumnOffset = item.ColumnOffset,
                BackgroundColor = item.BackgroundColor,
                BorderStyle = item.BorderStyle,
                BorderColor = item.BorderColor,
                ShowBorder = item.ShowBorder,
                Content = item.Content,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy,
                Columns = item.DataDashboardTableColumns
                    .OrderBy(c => c.DisplayOrder)
                    .Select(ToColumnViewModel)
                    .ToList()
            };

        public static TableColumnViewModel ToColumnViewModel(DataDashboardTableColumn item) =>
            new()
            {
                Id = item.Id,
                TableId = item.TableId,
                PropertyName = item.PropertyName,
                HeaderName = item.HeaderName,
                ValueFormatter = item.ValueFormatter,
                DisplayOrder = item.DisplayOrder,
                Width = item.Width,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy
            };
    }
}
