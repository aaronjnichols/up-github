using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.WebApi.Modules.SoftwareDeployment.Services;
using UnifiedPlatform.WebApi.Modules.SoftwareDeployment.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.SoftwareDeployment.Endpoints;

public static class PackageEndpoints
{
    public static void AddPackageEndpoints(this WebApplication app, BaseModule module)
    {
        var group = app.MapGroup(module.RootPath)
            .WithTags("Software Deployment - Packages")
            .RequireAuthorization(Security.SoftwareDeploymentAuthorizationPolicies.SoftwareDeploymentUserVerification);

        group.MapGet("/packages/search", SearchPackagesByName)
            .WithName("SearchPackagesByName")
            .WithSummary("Search available packages by name")
            .Produces<List<PDQPackage>>(StatusCodes.Status200OK)
            .Produces<string>(StatusCodes.Status500InternalServerError);

        group.MapGet("/computers/search", SearchComputersByName)
            .WithName("SearchComputersByName")
            .WithSummary("Search computers by name")
            .Produces<List<PDQDevice>>(StatusCodes.Status200OK)
            .Produces<string>(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> SearchPackagesByName(
        [FromQuery] string packageName,
        IPDQConnectService pdqService)
    {
        try
        {
            var packages = await pdqService.SearchPackagesByNameAsync(packageName);
            return Results.Ok(packages);
        }
        catch (Exception)
        {
            return Results.StatusCode(500);
        }
    }

    private static async Task<IResult> SearchComputersByName(
        [FromQuery] string computerName,
        IPDQConnectService pdqService)
    {
        try
        {
            var computers = await pdqService.SearchDevicesAsync(computerName);
            return Results.Ok(computers);
        }
        catch (Exception)
        {
            return Results.StatusCode(500);
        }
    }
}
