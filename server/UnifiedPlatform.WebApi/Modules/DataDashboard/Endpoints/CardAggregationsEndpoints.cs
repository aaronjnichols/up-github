using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Security;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public static class CardAggregationsEndpoints
    {
        public static void AddCardAggregationsEndpoints(this WebApplication app, string rootPath = "/")
        {
            var path = UrlExtensions.CombineUrlPath(rootPath, "cardaggregations");

            app.MapGet(path, GetAllAsync)
                .WithName("GetAllCardAggregations")
                .Produces<IEnumerable<CardAggregationViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "{id}"), GetByIdAsync)
                .WithName("GetCardAggregationById")
                .Produces<CardAggregationViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "card/{cardId}"), GetCardAggregationByCardAsync)
                .WithName("GetCardAggregationByCard")
                .Produces<CardAggregationViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapPost(path, CreateAsync)
                .WithName("CreateCardAggregation")
                .Produces<CardAggregationViewModel>(StatusCodes.Status201Created)
                .Accepts<CardAggregationViewModel>("application/json")
                .RequireAdmin();

            app.MapPut(UrlExtensions.CombineUrlPath(path, "{id}"), UpdateAsync)
                .WithName("UpdateCardAggregation")
                .Produces<CardAggregationViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<CardAggregationViewModel>("application/json")
                .RequireAdmin();

            app.MapDelete(UrlExtensions.CombineUrlPath(path, "{id}"), DeleteAsync)
                .WithName("DeleteCardAggregation")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAdmin();
        }

        private static async Task<IResult> GetAllAsync(string? applicationCode, ICardAggregationsService service)
        {
            var aggregations = await service.GetAllCardAggregations(applicationCode);
            return Results.Ok(aggregations.Select(ToViewModel));
        }

        private static async Task<IResult> GetByIdAsync(int id, ICardAggregationsService service)
        {
            var item = await service.GetCardAggregationById(id);
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        private static async Task<IResult> GetCardAggregationByCardAsync(int cardId, ICardAggregationsService service)
        {
            var item = await service.GetCardAggregationByCard(cardId);
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        private static async Task<IResult> CreateAsync(CardAggregationViewModel request, ICardAggregationsService service)
        {
            var created = await service.CreateCardAggregation(request);
            return Results.Created($"/data-dashboards/cardaggregations/{created.Id}", ToViewModel(created));
        }

        private static async Task<IResult> UpdateAsync(int id, CardAggregationViewModel request, ICardAggregationsService service)
        {
            request.Id = id;
            var updated = await service.UpdateCardAggregation(request);
            return updated == null ? Results.NotFound() : Results.Ok(ToViewModel(updated));
        }

        private static async Task<IResult> DeleteAsync(int id, ICardAggregationsService service)
        {
            var deleted = await service.SoftDeleteCardAggregation(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static CardAggregationViewModel ToViewModel(DataDashboardCardAggregation item) =>
            new()
            {
                Id = item.Id,
                CardId = item.CardId,
                AggregationType = item.AggregationType,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy
            };
    }
}
