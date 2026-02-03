using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints;

public static class CustomFieldEndpoints
{
    public static void AddCustomFieldEndpoints(this WebApplication app, IModule module)
    {
        var group = app.MapGroup(module.RootPath).WithTags("CustomFields");

        // GET /task-tracker/projects/{projectId}/custom-fields
        group.MapGet("/projects/{projectId:int}/custom-fields",
            async (int projectId, ICustomFieldService service) =>
                Results.Ok(await service.GetProjectCustomFieldsAsync(projectId)));

        // GET /task-tracker/custom-fields/personal
        group.MapGet("/custom-fields/personal",
            async (ICustomFieldService service) =>
                Results.Ok(await service.GetPersonalCustomFieldsAsync()));

        // GET /task-tracker/custom-fields/{id}
        group.MapGet("/custom-fields/{id:int}",
            async (int id, ICustomFieldService service) =>
            {
                var field = await service.GetCustomFieldByIdAsync(id);
                return field != null ? Results.Ok(field) : Results.NotFound();
            });

        // POST /task-tracker/custom-fields
        group.MapPost("/custom-fields",
            async ([FromBody] CreateCustomFieldDefinitionRequest request, ICustomFieldService service) =>
            {
                var result = await service.CreateCustomFieldAsync(request);
                return Results.Created($"{module.RootPath}/custom-fields/{result.Id}", result);
            });

        // PUT /task-tracker/custom-fields/{id}
        group.MapPut("/custom-fields/{id:int}",
            async (int id, [FromBody] UpdateCustomFieldDefinitionRequest request, ICustomFieldService service) =>
            {
                var result = await service.UpdateCustomFieldAsync(id, request);
                return result != null ? Results.Ok(result) : Results.NotFound();
            });

        // DELETE /task-tracker/custom-fields/{id}
        group.MapDelete("/custom-fields/{id:int}",
            async (int id, ICustomFieldService service) =>
                await service.DeleteCustomFieldAsync(id) ? Results.NoContent() : Results.NotFound());

        // POST /task-tracker/projects/{projectId}/custom-fields/reorder
        group.MapPost("/projects/{projectId:int}/custom-fields/reorder",
            async (int projectId, [FromBody] ReorderCustomFieldsRequest request, ICustomFieldService service) =>
            {
                await service.ReorderCustomFieldsAsync(projectId, request);
                return Results.NoContent();
            });

        // POST /task-tracker/custom-fields/personal/reorder
        group.MapPost("/custom-fields/personal/reorder",
            async ([FromBody] ReorderCustomFieldsRequest request, ICustomFieldService service) =>
            {
                await service.ReorderPersonalCustomFieldsAsync(request);
                return Results.NoContent();
            });

        // POST /task-tracker/custom-fields/{fieldId}/options
        group.MapPost("/custom-fields/{fieldId:int}/options",
            async (int fieldId, [FromBody] AddCustomFieldOptionRequest request, ICustomFieldService service) =>
            {
                var result = await service.AddOptionAsync(fieldId, request);
                return Results.Created($"{module.RootPath}/custom-fields/{fieldId}/options/{result.Id}", result);
            });

        // DELETE /task-tracker/custom-fields/options/{optionId}
        group.MapDelete("/custom-fields/options/{optionId:int}",
            async (int optionId, ICustomFieldService service) =>
                await service.DeleteOptionAsync(optionId) ? Results.NoContent() : Results.NotFound());
    }
}
