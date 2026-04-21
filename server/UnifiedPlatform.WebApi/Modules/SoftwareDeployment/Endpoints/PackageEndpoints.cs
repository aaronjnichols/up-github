using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.ExtensionMethods;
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
        [FromQuery] string? computerName,
        IPDQConnectService pdqService)
    {
        if (string.IsNullOrWhiteSpace(computerName))
        {
            return Error.Validation("Computer name is required.").ToProblemResult(StatusCodes.Status400BadRequest);
        }
        var normalizedComputerName = computerName.Trim();

        try
        {
            var computers = await pdqService.SearchDevicesAsync(normalizedComputerName);
            return Results.Ok(computers);
        }
        catch (ProblemDetailsException ex)
        {
            var problemDetails = new ProblemDetails
            {
                Detail = ex.ProblemDetails.Detail,
                Instance = $"/softwaredeployment/computers/search?computerName={Uri.EscapeDataString(normalizedComputerName)}",
                Status = ex.ProblemDetails.Status,
                Title = ex.ProblemDetails.Title,
                Type = ex.ProblemDetails.Type
            };
            problemDetails.Extensions["traceId"] = Activity.Current?.Id;
            return Results.Problem(problemDetails);
        }
        catch (Exception)
        {
            var problemDetails = new ProblemDetails
            {
                Detail = "An unexpected server error occurred while searching for computers.",
                Instance = $"/softwaredeployment/computers/search?computerName={Uri.EscapeDataString(normalizedComputerName)}",
                Status = StatusCodes.Status500InternalServerError,
                Title = "Computer search failed."
            };
            problemDetails.Extensions["traceId"] = Activity.Current?.Id;
            return Results.Problem(problemDetails);
        }
    }
}
