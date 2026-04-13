using UnifiedPlatform.WebApi.Modules.TaskTracker.Security;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints;

public static class MailboxConnectionEndpoints
{
    public static void AddMailboxConnectionEndpoints(this WebApplication app, IModule module)
    {
        var group = app.MapGroup(module.RootPath).WithTags("Mailbox Connections");

        group.MapGet("/projects/{projectId:int}/mailbox-connection", async (int projectId, IMailboxConnectionService service) =>
        {
            try
            {
                return Results.Ok(await service.GetConnectionAsync(projectId));
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }
        }).RequireAuthorization(TaskTrackerAuthorizationPolicies.TaskTrackerUserVerification);

        group.MapPost("/projects/{projectId:int}/mailbox-connection", async (int projectId, ConnectMailboxRequest request, IMailboxConnectionService service) =>
        {
            try
            {
                var connection = await service.ConnectMailboxAsync(projectId, request);
                return Results.Created($"{module.RootPath}/projects/{projectId}/mailbox-connection", connection);
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(ex.Message);
            }
        }).RequireAuthorization(TaskTrackerAuthorizationPolicies.TaskTrackerUserVerification);

        group.MapPost("/projects/{projectId:int}/mailbox-preview", async (int projectId, MailboxPreviewRequest request, IMailboxConnectionService service) =>
        {
            try
            {
                return Results.Ok(await service.PreviewMailboxAsync(projectId, request));
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(ex.Message);
            }
        }).RequireAuthorization(TaskTrackerAuthorizationPolicies.TaskTrackerUserVerification);

        group.MapDelete("/projects/{projectId:int}/mailbox-connection", async (int projectId, IMailboxConnectionService service) =>
        {
            try
            {
                await service.DisconnectMailboxAsync(projectId);
                return Results.NoContent();
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }
        }).RequireAuthorization(TaskTrackerAuthorizationPolicies.TaskTrackerUserVerification);

        group.MapPut("/projects/{projectId:int}/mailbox-connection", async (int projectId, UpdateMailboxConnectionRequest request, IMailboxConnectionService service) =>
        {
            try
            {
                return Results.Ok(await service.UpdateMailboxAsync(projectId, request));
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(ex.Message);
            }
        }).RequireAuthorization(TaskTrackerAuthorizationPolicies.TaskTrackerUserVerification);

        group.MapGet("/projects/{projectId:int}/shared-mailboxes", async (int projectId, string search, IMailboxConnectionService service) =>
        {
            if (search.Length > 100)
            {
                return Results.BadRequest(new { error = "Search term must not exceed 100 characters." });
            }

            try
            {
                return Results.Ok(await service.SearchSharedMailboxesAsync(projectId, search));
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }
        }).RequireAuthorization(TaskTrackerAuthorizationPolicies.TaskTrackerUserVerification);
    }
}
