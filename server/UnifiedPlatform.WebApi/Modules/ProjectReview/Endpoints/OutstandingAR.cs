using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.ProjectReview.Services;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Endpoints
{
    public static class OutstandingAR
    {
        public static void AddOutstandingAREndpoints(this WebApplication app, IModule module)
        {
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/outstandingar/alerts"), GetOutstandingARAlerts)
                                    .Produces<List<OutstandingARItem>>(StatusCodes.Status200OK)
                                    .Produces<string>(StatusCodes.Status400BadRequest)
                                    .Produces<string>(StatusCodes.Status401Unauthorized)
                                    .Produces<string>(StatusCodes.Status403Forbidden)
                                    .RequireAuthorization();

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/outstandingar/collections/{projectManagerEmployeeNumber}"), GetARCollections)
                                    .Produces<List<ARCollectionItem>>(StatusCodes.Status200OK)
                                    .Produces<string>(StatusCodes.Status400BadRequest)
                                    .Produces<string>(StatusCodes.Status401Unauthorized)
                                    .Produces<string>(StatusCodes.Status403Forbidden)
                                    .RequireAuthorization();

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/outstandingar/aging"), GetARAging)
                                    .Produces<List<ARAgingItem>>(StatusCodes.Status200OK)
                                    .Produces<string>(StatusCodes.Status400BadRequest)
                                    .Produces<string>(StatusCodes.Status401Unauthorized)
                                    .Produces<string>(StatusCodes.Status403Forbidden)
                                    .RequireAuthorization();
        }

        public static async Task<IResult> GetOutstandingARAlerts(IOutstandingARService outstandingARService)
        {
            var result = await outstandingARService.GetOutstandingARItems();

            return result.Match(
                onSuccess: items => Results.Ok(items),
                onFailure: error => error.ToProblemResult());
        }

        public static async Task<IResult> GetARCollections(IOutstandingARService outstandingARService,
                                                           ICurrentUserService currentUserService,
                                                           IEmployeesService employeesService,
                                                           string projectManagerEmployeeNumber)
        {
            string username = currentUserService.GetCurrentUser();
            var result = await outstandingARService.GetARCollections(username, projectManagerEmployeeNumber);

            return result.Match(
                onSuccess: collections => Results.Ok(collections),
                onFailure: error => error.Code switch
                {
                    "NotFound" => error.ToProblemResult(StatusCodes.Status404NotFound),
                    "Forbidden" => error.ToProblemResult(StatusCodes.Status403Forbidden),
                    _ => error.ToProblemResult()
                });
        }

        public static async Task<IResult> GetARAging(IOutstandingARService outstandingARService, string? projectManagerEmployeeNumber = null)
        {
            var result = await outstandingARService.GetARAging(projectManagerEmployeeNumber);

            return result.Match(
                onSuccess: items => Results.Ok(items),
                onFailure: error => error.ToProblemResult());
        }
    }
}
