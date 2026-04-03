using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints;

public static class StatusEndpoints
{
    public static void AddStatusEndpoints(this WebApplication app, IModule module)
    {
        var group = app.MapGroup(module.RootPath).WithTags("Statuses");

        group.MapGet("/projects/{projectId:int}/statuses",
            async (int projectId, IStatusService service) =>
            {
                try
                {
                    return Results.Ok(await service.GetProjectStatusesAsync(projectId));
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Forbid();
                }
            });

        group.MapGet("/statuses/personal",
            async (IStatusService service) =>
                Results.Ok(await service.GetPersonalStatusesAsync()));

        group.MapPost("/statuses",
            async ([FromBody] CreateStatusRequest request, IStatusService service) =>
            {
                var result = await service.CreateStatusAsync(request);
                return Results.Created($"{module.RootPath}/statuses/{result.Id}", result);
            });

        group.MapPut("/statuses/{id:int}",
            async (int id, [FromBody] UpdateStatusRequest request, IStatusService service) =>
            {
                var result = await service.UpdateStatusAsync(id, request);
                return result != null ? Results.Ok(result) : Results.NotFound();
            });

        group.MapDelete("/statuses/{id:int}",
            async (int id, IStatusService service) =>
            {
                try
                {
                    var result = await service.DeleteStatusAsync(id);
                    return result ? Results.NoContent() : Results.NotFound();
                }
                catch (InvalidOperationException ex)
                {
                    return Error.Validation(ex.Message).ToProblemResult();
                }
            });

        group.MapPost("/projects/{projectId:int}/statuses/reorder",
            async (int projectId, [FromBody] ReorderStatusesRequest request, IStatusService service) =>
            {
                await service.ReorderProjectStatusesAsync(projectId, request);
                return Results.NoContent();
            });

        group.MapPost("/statuses/personal/reorder",
            async ([FromBody] ReorderStatusesRequest request, IStatusService service) =>
            {
                await service.ReorderPersonalStatusesAsync(request);
                return Results.NoContent();
            });
    }
}
