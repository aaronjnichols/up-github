using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Security;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public static class CardTypesEndpoints
    {
        public static void AddCardTypesEndpoints(this WebApplication app, string rootPath = "/")
        {
            var path = UrlExtensions.CombineUrlPath(rootPath, "cardtypes");

            app.MapGet(path, GetAllAsync)
                .WithName("GetAllCardTypes")
                .Produces<IEnumerable<CardTypeViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(path, "{id}"), GetByIdAsync)
                .WithName("GetCardTypeById")
                .Produces<CardTypeViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapPost(path, CreateAsync)
                .WithName("CreateCardType")
                .Produces<CardTypeViewModel>(StatusCodes.Status201Created)
                .Accepts<CardTypeViewModel>("application/json")
                .RequireAdmin();

            app.MapPut(UrlExtensions.CombineUrlPath(path, "{id}"), UpdateAsync)
                .WithName("UpdateCardType")
                .Produces<CardTypeViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<CardTypeViewModel>("application/json")
                .RequireAdmin();

            app.MapDelete(UrlExtensions.CombineUrlPath(path, "{id}"), DeleteAsync)
                .WithName("DeleteCardType")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAdmin();
        }

        private static async Task<IResult> GetAllAsync(ICardTypesService service)
        {
            var cardTypes = await service.GetAllCardTypes();
            return Results.Ok(cardTypes.Select(ToViewModel));
        }

        private static async Task<IResult> GetByIdAsync(int id, ICardTypesService service)
        {
            var item = await service.GetCardTypeById(id);
            return item == null ? Results.NotFound() : Results.Ok(ToViewModel(item));
        }

        private static async Task<IResult> CreateAsync(CardTypeViewModel request, ICardTypesService service)
        {
            var created = await service.CreateCardType(request);
            return Results.Created($"/data-dashboards/cardtypes/{created.Id}", ToViewModel(created));
        }

        private static async Task<IResult> UpdateAsync(int id, CardTypeViewModel request, ICardTypesService service)
        {
            request.Id = id;
            var updated = await service.UpdateCardType(request);
            return updated == null ? Results.NotFound() : Results.Ok(ToViewModel(updated));
        }

        private static async Task<IResult> DeleteAsync(int id, ICardTypesService service)
        {
            var deleted = await service.SoftDeleteCardType(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static CardTypeViewModel ToViewModel(DataDashboardCardType item) =>
            new()
            {
                Id = item.Id,
                Code = item.Code,
                Name = item.Name,
                Description = item.Description,
                CreatedUtc = item.CreatedUtc,
                CreatedBy = item.CreatedBy,
                ModifiedUtc = item.ModifiedUtc,
                ModifiedBy = item.ModifiedBy,
                IsMetric = item.IsMetric
            };
    }
}
