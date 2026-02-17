using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints;

public static class CustomFieldEndpoints
{
    public static void AddCustomFieldEndpoints(this WebApplication app, IModule module)
    {
        var group = app.MapGroup(module.RootPath).WithTags("CustomFields");

        group.MapGet("/projects/{projectId:int}/custom-fields",
            async (int projectId, ICustomFieldService service) =>
                Results.Ok(await service.GetProjectCustomFieldsAsync(projectId)));

        group.MapGet("/custom-fields/personal",
            async (ICustomFieldService service) =>
                Results.Ok(await service.GetPersonalCustomFieldsAsync()));

        group.MapGet("/custom-fields/{id:int}",
            async (int id, ICustomFieldService service) =>
            {
                var field = await service.GetCustomFieldByIdAsync(id);
                return field != null ? Results.Ok(field) : Results.NotFound();
            });

        group.MapPost("/custom-fields",
            async ([FromBody] CreateCustomFieldDefinitionRequest request, ICustomFieldService service, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                var result = await service.CreateCustomFieldAsync(request);

                if (result.ProjectId.HasValue)
                {
                    var username = currentUserService.GetCurrentUser();
                    await notificationService.NotifyCustomFieldCreatedAsync(result.ProjectId.Value, result, username);
                }

                return Results.Created($"{module.RootPath}/custom-fields/{result.Id}", result);
            });

        group.MapPut("/custom-fields/{id:int}",
            async (int id, [FromBody] UpdateCustomFieldDefinitionRequest request, ICustomFieldService service, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                var result = await service.UpdateCustomFieldAsync(id, request);
                if (result == null) return Results.NotFound();

                if (result.ProjectId.HasValue)
                {
                    var username = currentUserService.GetCurrentUser();
                    await notificationService.NotifyCustomFieldUpdatedAsync(result.ProjectId.Value, result, username);
                }

                return Results.Ok(result);
            });

        group.MapDelete("/custom-fields/{id:int}",
            async (int id, ICustomFieldService service, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService, UnifiedPlatformDataContext dbContext) =>
            {
                var field = await dbContext.TaskTrackerCustomFieldDefinitions
                    .Where(f => f.Id == id && !f.IsDeleted)
                    .Select(f => new { f.ProjectId })
                    .FirstOrDefaultAsync();

                var result = await service.DeleteCustomFieldAsync(id);
                if (!result) return Results.NotFound();

                if (field?.ProjectId.HasValue == true)
                {
                    var username = currentUserService.GetCurrentUser();
                    await notificationService.NotifyCustomFieldDeletedAsync(field.ProjectId.Value, id, username);
                }

                return Results.NoContent();
            });

        group.MapPost("/projects/{projectId:int}/custom-fields/reorder",
            async (int projectId, [FromBody] ReorderCustomFieldsRequest request, ICustomFieldService service) =>
            {
                await service.ReorderCustomFieldsAsync(projectId, request);
                return Results.NoContent();
            });

        group.MapPost("/custom-fields/personal/reorder",
            async ([FromBody] ReorderCustomFieldsRequest request, ICustomFieldService service) =>
            {
                await service.ReorderPersonalCustomFieldsAsync(request);
                return Results.NoContent();
            });

        group.MapPost("/custom-fields/{fieldId:int}/options",
            async (int fieldId, [FromBody] AddCustomFieldOptionRequest request, ICustomFieldService service, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                var result = await service.AddOptionAsync(fieldId, request);

                var field = await service.GetCustomFieldByIdAsync(fieldId);
                if (field?.ProjectId.HasValue == true)
                {
                    var username = currentUserService.GetCurrentUser();
                    await notificationService.NotifyCustomFieldOptionAddedAsync(field.ProjectId.Value, fieldId, result, username);
                }

                return Results.Created($"{module.RootPath}/custom-fields/{fieldId}/options/{result.Id}", result);
            });

        group.MapDelete("/custom-fields/options/{optionId:int}",
            async (int optionId, ICustomFieldService service, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService, UnifiedPlatformDataContext dbContext) =>
            {
                var option = await dbContext.TaskTrackerCustomFieldOptions
                    .Include(o => o.CustomFieldDefinition)
                    .Where(o => o.Id == optionId)
                    .Select(o => new { o.CustomFieldDefinitionId, o.CustomFieldDefinition.ProjectId })
                    .FirstOrDefaultAsync();

                var result = await service.DeleteOptionAsync(optionId);
                if (!result) return Results.NotFound();

                if (option?.ProjectId.HasValue == true)
                {
                    var username = currentUserService.GetCurrentUser();
                    await notificationService.NotifyCustomFieldOptionDeletedAsync(option.ProjectId.Value, option.CustomFieldDefinitionId, optionId, username);
                }

                return Results.NoContent();
            });
    }
}
