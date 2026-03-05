using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Middleware;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public static class SectionsEndpoints
    {
        private const string AdminClaim = "ESGDASHBOARD_ADMIN";

        public static void AddSectionsEndpoints(this WebApplication app, string rootPath = "/")
        {
            var path = UrlExtensions.CombineUrlPath(rootPath, "sections");

            app.MapGet(path, GetAllAsync)
                .WithName("GetAllSections")
                .Produces<IEnumerable<SectionViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "{id}"), GetByIdAsync)
                .WithName("GetSectionById")
                .Produces<SectionViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "dashboard/{dashboardId}"), GetSectionsByDashboardAsync)
                .WithName("GetSectionsByDashboard")
                .Produces<IEnumerable<SectionViewModel>>(StatusCodes.Status200OK);

            app.MapPost(path, CreateAsync)
                .WithName("CreateSection")
                .Produces<SectionViewModel>(StatusCodes.Status201Created)
                .Accepts<SectionViewModel>("application/json");

            app.MapPut(UrlExtensions.CombineUrlPath(path, "{id}"), UpdateAsync)
                .WithName("UpdateSection")
                .Produces<SectionViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<SectionViewModel>("application/json");

            app.MapDelete(UrlExtensions.CombineUrlPath(path, "{id}"), DeleteAsync)
                .WithName("DeleteSection")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound);
        }

        private static async Task<IResult> GetAllAsync(bool? includeInactive, ISectionsService service, IDashboardsService dashboardsService, HttpContext context)
        {
            var includeInactiveValue = includeInactive ?? false;
            var isAdmin = IsAdmin(context);

            if (includeInactiveValue && !isAdmin)
            {
                return Results.Forbid();
            }

            var sections = await service.GetAllSections();
            if (!includeInactiveValue)
            {
                if (!isAdmin)
                {
                    var allDashboards = await dashboardsService.GetAllDashboards();
                    var publicDashboardIds = allDashboards
                        .Where(d => d.IsPublic)
                        .Select(d => d.Id)
                        .ToHashSet();
                    sections = sections
                        .Where(s => s.IsActive && publicDashboardIds.Contains(s.DashboardId))
                        .ToList();
                }
                else
                {
                    sections = sections.Where(s => s.IsActive).ToList();
                }
            }
            return Results.Ok(sections.Select(ToViewModel));
        }

        private static async Task<IResult> GetByIdAsync(int id, bool? includeInactive, ISectionsService service, HttpContext context)
        {
            var includeInactiveValue = includeInactive ?? false;
            var isAdmin = IsAdmin(context);

            if (includeInactiveValue && !isAdmin)
            {
                return Results.Forbid();
            }

            var item = await service.GetSectionById(id);
            if (item is not null && !includeInactiveValue && !isAdmin)
            {
                var isPublicDashboard = item.Dashboard?.IsPublic ?? false;
                if (!item.IsActive || !isPublicDashboard)
                {
                    return Results.NotFound();
                }
            }
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        private static async Task<IResult> GetSectionsByDashboardAsync(int dashboardId, bool? includeInactive, ISectionsService service, IDashboardsService dashboardsService, HttpContext context)
        {
            var includeInactiveValue = includeInactive ?? false;
            var isAdmin = IsAdmin(context);

            if (includeInactiveValue && !isAdmin)
            {
                return Results.Forbid();
            }

            if (!includeInactiveValue && !isAdmin)
            {
                var dashboard = await dashboardsService.GetDashboardById(dashboardId);
                if (dashboard is null || !dashboard.IsPublic)
                {
                    return Results.Ok(Array.Empty<SectionViewModel>());
                }
            }

            var sections = await service.GetSectionsByDashboard(dashboardId);
            if (!includeInactiveValue)
            {
                sections = sections.Where(s => s.IsActive).ToList();
            }
            return Results.Ok(sections.Select(ToViewModel));
        }

        private static async Task<IResult> CreateAsync(SectionViewModel request, ISectionsService service)
        {
            var created = await service.CreateSection(request);
            return Results.Created($"/data-dashboards/sections/{created.Id}", ToViewModel(created));
        }

        private static async Task<IResult> UpdateAsync(int id, SectionViewModel request, ISectionsService service)
        {
            request.Id = id;
            var updated = await service.UpdateSection(request);
            return updated == null ? Results.NotFound() : Results.Ok(ToViewModel(updated));
        }

        private static async Task<IResult> DeleteAsync(int id, ISectionsService service)
        {
            var deleted = await service.SoftDeleteSection(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static SectionViewModel ToViewModel(DataDashboardSection item) =>
            new()
            {
                Id = item.Id,
                DashboardId = item.DashboardId,
                Title = item.Title,
                Description = item.Description,
                Content = item.Content,
                DisplayOrder = item.DisplayOrder,
                ColumnCount = item.ColumnCount,
                ColumnSpan = item.ColumnSpan,
                ColumnOffset = item.ColumnOffset,
                IsCollapsible = item.IsCollapsible,
                IsCollapsedByDefault = item.IsCollapsedByDefault,
                BackgroundColor = item.BackgroundColor,
                BorderStyle = item.BorderStyle,
                BorderColor = item.BorderColor,
                ShowBorder = item.ShowBorder,
                TitleJustify = item.TitleJustify,
                TitleSize = item.TitleSize,
                DescriptionJustify = item.DescriptionJustify,
                DescriptionSize = item.DescriptionSize,
                TextColor = item.TextColor,
                Padding = item.Padding,
                IsActive = item.IsActive,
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
