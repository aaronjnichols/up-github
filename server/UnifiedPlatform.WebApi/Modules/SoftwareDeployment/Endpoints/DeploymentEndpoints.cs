using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.SoftwareDeployment.Services;
using UnifiedPlatform.WebApi.Modules.SoftwareDeployment.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.SoftwareDeployment.Endpoints;

public static class DeploymentEndpoints
{
    public static void AddDeploymentEndpoints(this WebApplication app, BaseModule module)
    {
        var group = app.MapGroup(module.RootPath)
            .WithTags("Software Deployment")
            .RequireAuthorization(Security.SoftwareDeploymentAuthorizationPolicies.SoftwareDeploymentUserVerification);

        group.MapPost("/deploy", Deploy)
            .WithName("DeployPackage")
            .WithSummary("Deploy a software package to a computer")
            .Accepts<DeployRequest>("application/json")
            .Produces<Deployment>(StatusCodes.Status200OK)
            .Produces<string>(StatusCodes.Status400BadRequest)
            .Produces<string>(StatusCodes.Status500InternalServerError);

        group.MapGet("/history", GetDeploymentHistory)
            .WithName("GetDeploymentHistory")
            .WithSummary("Get the deployment history since a specified time")
            .Produces<List<Deployment>>(StatusCodes.Status200OK)
            .Produces<string>(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> Deploy(
        [FromBody] DeployRequest request,
        ISoftwareDeploymentService deploymentService,
        HttpContext context)
    {
        try
        {
            var result = await deploymentService.DeployPackageAsync(request);

            return Results.Ok(result);
        }
        catch (ArgumentException ex)
        {
            return Error.Validation(ex.Message).ToProblemResult();
        }
        catch (Exception)
        {
            return Results.StatusCode(500);
        }
    }

    private static async Task<IResult> GetDeploymentHistory(
        [FromQuery] long sinceTimeUTC,
        ISoftwareDeploymentService deploymentService)
    {
        try
        {
            var history = await deploymentService.GetDeploymentHistoryAsync(DateTimeOffset.FromUnixTimeMilliseconds(sinceTimeUTC));

            return Results.Ok(history);
        }
        catch (Exception)
        {
            return Results.StatusCode(500);
        }
    }

}
