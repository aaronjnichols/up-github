using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.NavigationRoutes.Security;
using UnifiedPlatform.WebApi.Modules.NavigationRoutes.Services;
using UnifiedPlatform.WebApi.Modules.NavigationRoutes.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.NavigationRoutes
{
    public static class NavigationRoutesEndpoints
    {
        public static void AddNavigationRoutesEndpoints(this WebApplication app, IModule module)
        {
            var group = app.MapGroup(module.RootPath)
                .WithTags("NavigationRoutes");

            group.MapGet("/", GetNavigationRoutes)
                .WithName("GetNavigationRoutes")
                .WithSummary("Get all navigation routes")
                .Produces<List<NavigationRouteManagementViewModel>>(StatusCodes.Status200OK)
                .RequireAuthorization(NavigationRouteAuthorizationPolicies.NavigationRouteUserVerification);

            group.MapGet("/{id}", GetNavigationRoute)
                .WithName("GetNavigationRoute")
                .WithSummary("Get a navigation route by ID")
                .Produces<NavigationRouteManagementViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(NavigationRouteAuthorizationPolicies.NavigationRouteUserVerification);

            group.MapPost("/", CreateNavigationRoute)
                .WithName("CreateNavigationRoute")
                .WithSummary("Create a new navigation route")
                .Accepts<NavigationRouteSubmission>("application/json")
                .Produces<NavigationRouteManagementViewModel>(StatusCodes.Status201Created)
                .Produces(StatusCodes.Status500InternalServerError)
                .RequireAuthorization(NavigationRouteAuthorizationPolicies.NavigationRouteAdminVerification);

            group.MapPut("/{id}", UpdateNavigationRoute)
                .WithName("UpdateNavigationRoute")
                .WithSummary("Update an existing navigation route")
                .Accepts<NavigationRouteSubmission>("application/json")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status500InternalServerError)
                .RequireAuthorization(NavigationRouteAuthorizationPolicies.NavigationRouteAdminVerification);

            group.MapDelete("/{id}", DeleteNavigationRoute)
                .WithName("DeleteNavigationRoute")
                .WithSummary("Delete a navigation route")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status500InternalServerError)
                .RequireAuthorization(NavigationRouteAuthorizationPolicies.NavigationRouteAdminVerification);
        }

        private static async Task<IResult> GetNavigationRoutes(INavigationRoutesService navigationRoutesService)
        {
            var result = await navigationRoutesService.GetNavigationRoutesAsync();

            return result.Match(
                onSuccess: routes => Results.Ok(routes),
                onFailure: error => error.ToProblemResult());
        }

        private static async Task<IResult> GetNavigationRoute(int id, INavigationRoutesService navigationRoutesService)
        {
            var result = await navigationRoutesService.GetNavigationRouteAsync(id);

            return result.Match(
                onSuccess: route => Results.Ok(route),
                onFailure: error => error.Code == "NotFound"
                    ? error.ToProblemResult(StatusCodes.Status404NotFound)
                    : error.ToProblemResult());
        }

        private static async Task<IResult> CreateNavigationRoute(
            [FromBody] NavigationRouteSubmission navigationRouteSubmission,
            INavigationRoutesService navigationRoutesService)
        {
            var result = await navigationRoutesService.CreateNavigationRouteAsync(navigationRouteSubmission);

            return result.Match(
                onSuccess: createdRoute => Results.Created($"/navigation-routes/{createdRoute.Id}", createdRoute),
                onFailure: error => error.ToProblemResult());
        }

        private static async Task<IResult> UpdateNavigationRoute(
            int id,
            [FromBody] NavigationRouteSubmission navigationRouteSubmission,
            INavigationRoutesService navigationRoutesService)
        {
            var result = await navigationRoutesService.UpdateNavigationRouteAsync(id, navigationRouteSubmission);

            return result.Match(
                onSuccess: () => Results.NoContent(),
                onFailure: error => error.Code == "NotFound"
                    ? error.ToProblemResult(StatusCodes.Status404NotFound)
                    : error.ToProblemResult());
        }

        private static async Task<IResult> DeleteNavigationRoute(
            int id,
            INavigationRoutesService navigationRoutesService)
        {
            var result = await navigationRoutesService.DeleteNavigationRouteAsync(id);

            return result.Match(
                onSuccess: () => Results.NoContent(),
                onFailure: error => error.Code == "NotFound"
                    ? error.ToProblemResult(StatusCodes.Status404NotFound)
                    : error.ToProblemResult());
        }
    }
}
