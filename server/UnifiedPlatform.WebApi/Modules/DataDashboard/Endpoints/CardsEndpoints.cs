using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Security;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public static class CardsEndpoints
    {
        public static void AddCardsEndpoints(this WebApplication app, string rootPath = "/")
        {
            var path = UrlExtensions.CombineUrlPath(rootPath, "cards");

            app.MapGet(path, GetAllAsync)
                .WithName("GetAllCards")
                .Produces<IEnumerable<CardViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "{id}"), GetByIdAsync)
                .WithName("GetCardById")
                .Produces<CardViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "dashboard/{dashboardId}"), GetCardsByDashboardAsync)
                .WithName("GetCardsByDashboard")
                .Produces<IEnumerable<CardViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "section/{sectionId}"), GetCardsBySectionAsync)
                .WithName("GetCardsBySection")
                .Produces<IEnumerable<CardViewModel>>(StatusCodes.Status200OK);

            app.MapPost(path, CreateAsync)
                .WithName("CreateCard")
                .Produces<CardViewModel>(StatusCodes.Status201Created)
                .Accepts<CardViewModel>("application/json")
                .RequireAdmin();

            app.MapPut(UrlExtensions.CombineUrlPath(path, "{id}"), UpdateAsync)
                .WithName("UpdateCard")
                .Produces<CardViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<CardViewModel>("application/json")
                .RequireAdmin();

            app.MapDelete(UrlExtensions.CombineUrlPath(path, "{id}"), DeleteAsync)
                .WithName("DeleteCard")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAdmin();

            app.MapPost(UrlExtensions.CombineUrlPath(path, "{id}/duplicate"), DuplicateAsync)
                .WithName("DuplicateCard")
                .Produces<CardViewModel>(StatusCodes.Status201Created)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAdmin();
        }

        private static async Task<IResult> GetAllAsync(bool? includeInactive, ICardsService service, HttpContext context)
        {
            var includeInactiveValue = includeInactive ?? false;

            if (includeInactiveValue && !DataDashboardSecurity.IsAdmin(context))
            {
                return Results.Forbid();
            }

            var cards = await service.GetAllCards(includeInactiveValue);
            return Results.Ok(cards.Select(ToViewModel));
        }

        private static async Task<IResult> GetByIdAsync(int id, bool? includeInactive, ICardsService service, HttpContext context)
        {
            var includeInactiveValue = includeInactive ?? false;

            if (includeInactiveValue && !DataDashboardSecurity.IsAdmin(context))
            {
                return Results.Forbid();
            }

            var item = await service.GetCardById(id, includeInactiveValue);
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        private static async Task<IResult> GetCardsByDashboardAsync(int dashboardId, bool? includeInactive, ICardsService service, HttpContext context)
        {
            var includeInactiveValue = includeInactive ?? false;

            if (includeInactiveValue && !DataDashboardSecurity.IsAdmin(context))
            {
                return Results.Forbid();
            }

            var cards = await service.GetCardsByDashboard(dashboardId, includeInactiveValue);
            return Results.Ok(cards.Select(ToViewModel));
        }

        private static async Task<IResult> GetCardsBySectionAsync(int sectionId, bool? includeInactive, ICardsService service, HttpContext context)
        {
            var includeInactiveValue = includeInactive ?? false;

            if (includeInactiveValue && !DataDashboardSecurity.IsAdmin(context))
            {
                return Results.Forbid();
            }

            var cards = await service.GetCardsBySection(sectionId, includeInactiveValue);
            return Results.Ok(cards.Select(ToViewModel));
        }

        private static async Task<IResult> CreateAsync(CardViewModel request, ICardsService service)
        {
            var created = await service.CreateCard(request);
            return Results.Created($"/data-dashboards/cards/{created.Id}", ToViewModel(created));
        }

        private static async Task<IResult> UpdateAsync(int id, CardViewModel request, ICardsService service)
        {
            request.Id = id;
            var updated = await service.UpdateCard(request);
            return updated == null ? Results.NotFound() : Results.Ok(ToViewModel(updated));
        }

        private static async Task<IResult> DeleteAsync(int id, ICardsService service)
        {
            var deleted = await service.SoftDeleteCard(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static async Task<IResult> DuplicateAsync(int id, ICardsService service)
        {
            var duplicated = await service.DuplicateCard(id);
            return duplicated == null
                ? Results.NotFound()
                : Results.Created($"/data-dashboards/cards/{duplicated.Id}", ToViewModel(duplicated));
        }

        private static CardViewModel ToViewModel(DataDashboardCard item) =>
            new()
            {
                Id = item.Id,
                DashboardId = item.DashboardId,
                CardTypeId = item.CardTypeId,
                MetricId = item.MetricId,
                SectionId = item.SectionId,
                Title = item.Title,
                Description = item.Description,
                DisplayOrder = item.DisplayOrder,
                IsActive = item.IsActive,
                BackgroundColor = item.BackgroundColor,
                BorderStyle = item.BorderStyle,
                BorderColor = item.BorderColor,
                ShowBorder = item.ShowBorder,
                ShowAggregationStrategy = item.ShowAggregationStrategy,
                Prefix = item.Prefix,
                Suffix = item.Suffix,
                ColumnSpan = item.ColumnSpan,
                ColumnOffset = item.ColumnOffset,
                Content = item.Content,
                MetricTextSize = item.MetricTextSize,
                MetricTextColor = item.MetricTextColor,
                MetricContentJustify = item.MetricContentJustify,
                ContentVerticalAlign = item.ContentVerticalAlign,
                RoundEnabled = item.RoundEnabled,
                RoundMode = item.RoundMode,
                RoundDecimalPlaces = item.RoundDecimalPlaces,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy
            };
    }
}
