using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.WebApi.Modules.Observatory.Security;
using UnifiedPlatform.WebApi.Modules.Observatory.Services;
using UnifiedPlatform.WebApi.Modules.Observatory.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Observatory.Endpoints;

public static class ObservatoryEndpoints
{
    public static void AddObservatoryEndpoints(this WebApplication app, BaseModule module)
    {
        var group = app.MapGroup(module.RootPath)
            .WithTags("Observatory")
            .RequireAuthorization(ObservatoryAuthorizationPolicies.ObservatoryUserVerification);

        group.MapGet("/logs", GetLogs)
            .WithName("GetObservatoryLogs")
            .Produces<List<ObservatoryActivityLogViewModel>>(StatusCodes.Status200OK);
    }

    private static async Task<IResult> GetLogs(
        [FromQuery] bool historical,
        IObservatoryActivityService observatoryActivityService)
    {
        return Results.Ok(await observatoryActivityService.GetLogsAsync(historical));
    }
}
