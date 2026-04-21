using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.ProjectLocator.Common.Contracts.V1;
using UnifiedPlatform.WebApi.Modules.NetworkMonitor.Security;
using UnifiedPlatform.WebApi.Modules.NetworkMonitor.Services;
using UnifiedPlatform.WebApi.Modules.NetworkMonitor.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.NetworkMonitor.Endpoints;

public static class CollectorEndpoints
{
    public static void AddCollectorEndpoints(this WebApplication app, BaseModule module, bool collectorEndpointsEnabled)
    {
        var group = app.MapGroup(module.RootPath)
            .WithTags("NetworkMonitor");

        var userGroup = group.MapGroup("/collectors")
            .RequireAuthorization(NetworkMonitorAuthorizationPolicies.NetworkMonitorUserVerification);

        userGroup.MapGet(string.Empty, GetCollectorsAsync)
            .WithName("GetNetworkMonitorCollectors")
            .Produces<IReadOnlyList<CollectorStatusViewModel>>(StatusCodes.Status200OK);

        userGroup.MapGet("/{collectorIdentifier}", GetCollectorAsync)
            .WithName("GetNetworkMonitorCollector")
            .Produces<CollectorStatusViewModel>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        if (!collectorEndpointsEnabled)
        {
            return;
        }

        var machineGroup = group.MapGroup("/collectors/agent")
            .RequireAuthorization(NetworkMonitorAuthorizationPolicies.NetworkMonitorBootstrapKey);

        machineGroup.MapPost("/register", RegisterCollectorAgentAsync)
            .WithName("RegisterNetworkMonitorCollectorAgent")
            .Accepts<CollectorRegistrationRequest>("application/json")
            .Produces<CollectorRegistrationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);

        var heartbeatGroup = group.MapGroup("/collectors/agent");

        heartbeatGroup.MapPost("/heartbeat", RecordCollectorHeartbeatAsync)
            .WithName("RecordNetworkMonitorCollectorHeartbeat")
            .Accepts<CollectorHeartbeatRequest>("application/json")
            .Produces<CollectorHeartbeatResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> GetCollectorsAsync(
        INetworkMonitorCollectorService collectorService,
        CancellationToken cancellationToken)
    {
        return Results.Ok(await collectorService.GetCollectorsAsync(cancellationToken));
    }

    private static async Task<IResult> GetCollectorAsync(
        string collectorIdentifier,
        INetworkMonitorCollectorService collectorService,
        CancellationToken cancellationToken)
    {
        try
        {
            var collector = await collectorService.GetCollectorAsync(collectorIdentifier, cancellationToken);
            return collector is null ? Results.NotFound() : Results.Ok(collector);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(ex.Message);
        }
    }

    private static async Task<IResult> RegisterCollectorAgentAsync(
        [FromBody] CollectorRegistrationRequest request,
        HttpContext httpContext,
        INetworkMonitorCollectorService collectorService,
        CancellationToken cancellationToken)
    {
        try
        {
            var collector = await collectorService.RegisterCollectorAgentAsync(
                request,
                httpContext.Connection.RemoteIpAddress?.ToString(),
                cancellationToken);
            return Results.Ok(collector);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(ex.Message);
        }
    }

    private static async Task<IResult> RecordCollectorHeartbeatAsync(
        [FromBody] CollectorHeartbeatRequest request,
        HttpContext httpContext,
        INetworkMonitorCollectorService collectorService,
        CancellationToken cancellationToken)
    {
        try
        {
            var collectorToken = httpContext.Request.Headers[NetworkMonitorHeaderNames.CollectorToken].FirstOrDefault();
            var response = await collectorService.RecordHeartbeatAsync(
                request,
                collectorToken,
                httpContext.Connection.RemoteIpAddress?.ToString(),
                cancellationToken);
            return response is null ? Results.NotFound() : Results.Ok(response);
        }
        catch (UnauthorizedAccessException)
        {
            return Results.Unauthorized();
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(ex.Message);
        }
    }
}
