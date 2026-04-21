using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Security;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public static class CardDateRangeFiltersEndpoints
    {
        public static void AddCardDateRangeFiltersEndpoints(this WebApplication app, string rootPath = "/")
        {
            var path = UrlExtensions.CombineUrlPath(rootPath, "carddaterangefilters");

            app.MapGet(path, GetAllAsync)
                .WithName("GetAllCardDateRangeFilters")
                .Produces<IEnumerable<CardDateRangeFilterViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "{id}"), GetByIdAsync)
                .WithName("GetCardDateRangeFilterById")
                .Produces<CardDateRangeFilterViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "card/{cardId}"), GetByCardAsync)
                .WithName("GetCardDateRangeFilterByCard")
                .Produces<CardDateRangeFilterViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapPost(path, CreateAsync)
                .WithName("CreateCardDateRangeFilter")
                .Produces<CardDateRangeFilterViewModel>(StatusCodes.Status201Created)
                .Accepts<CardDateRangeFilterViewModel>("application/json")
                .RequireAdmin();

            app.MapPut(UrlExtensions.CombineUrlPath(path, "{id}"), UpdateAsync)
                .WithName("UpdateCardDateRangeFilter")
                .Produces<CardDateRangeFilterViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<CardDateRangeFilterViewModel>("application/json")
                .RequireAdmin();

            app.MapDelete(UrlExtensions.CombineUrlPath(path, "{id}"), DeleteAsync)
                .WithName("DeleteCardDateRangeFilter")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAdmin();
        }

        private static async Task<IResult> GetAllAsync(string? applicationCode, ICardDateRangeFiltersService service)
        {
            var filters = await service.GetAllCardDateRangeFilters(applicationCode);
            return Results.Ok(filters.Select(ToViewModel));
        }

        private static async Task<IResult> GetByIdAsync(int id, ICardDateRangeFiltersService service)
        {
            var item = await service.GetCardDateRangeFilterById(id);
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        private static async Task<IResult> GetByCardAsync(int cardId, ICardDateRangeFiltersService service)
        {
            var item = await service.GetCardDateRangeFilterByCard(cardId);
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        private static async Task<IResult> CreateAsync(CardDateRangeFilterViewModel request, ICardDateRangeFiltersService service)
        {
            var created = await service.CreateCardDateRangeFilter(request);
            return Results.Created($"/data-dashboards/carddaterangefilters/{created.Id}", ToViewModel(created));
        }

        private static async Task<IResult> UpdateAsync(int id, CardDateRangeFilterViewModel request, ICardDateRangeFiltersService service)
        {
            request.Id = id;
            var updated = await service.UpdateCardDateRangeFilter(request);
            return updated == null ? Results.NotFound() : Results.Ok(ToViewModel(updated));
        }

        private static async Task<IResult> DeleteAsync(int id, ICardDateRangeFiltersService service)
        {
            var deleted = await service.SoftDeleteCardDateRangeFilter(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static CardDateRangeFilterViewModel ToViewModel(DataDashboardCardDateRangeFilter item) =>
            new()
            {
                Id = item.Id,
                CardId = item.CardId,
                StartDateUtc = item.StartDateUtc,
                EndDateUtc = item.EndDateUtc,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy
            };
    }
}
