using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints
{
    public static class ProjectTemplateEndpoints
    {
        public static void AddProjectTemplateEndpoints(this WebApplication app, IModule module)
        {
            var group = app.MapGroup(module.RootPath).WithTags("Project Templates");

            group.MapGet("/templates", async (IProjectTemplateService templateService) =>
            {
                return Results.Ok(await templateService.GetTemplatesAsync());
            }).WithName("GetTemplates");

            group.MapGet("/templates/{id:int}", async (int id, IProjectTemplateService templateService) =>
            {
                var template = await templateService.GetTemplateByIdAsync(id);
                return template != null ? Results.Ok(template) : Results.NotFound();
            }).WithName("GetTemplateById");

            group.MapPost("/templates/from-project", async ([FromBody] CreateTemplateRequest request, IProjectTemplateService templateService) =>
            {
                var result = await templateService.CreateTemplateFromProjectAsync(request.ProjectId, request.Name, request.Description, request.TaskIds);
                return Results.Created($"{module.RootPath}/templates/{result.Id}", result);
            }).WithName("CreateTemplateFromProject");

            group.MapPost("/templates/{id:int}/apply", async (int id, [FromQuery] string name, [FromQuery] string? description, IProjectTemplateService templateService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                var result = await templateService.CreateProjectFromTemplateAsync(id, name, description);
                var username = currentUserService.GetCurrentUser();
                await notificationService.NotifyProjectCreatedAsync(result, username);
                return Results.Ok(result);
            }).WithName("CreateProjectFromTemplate");

            group.MapPut("/templates/{id:int}", async (int id, [FromBody] UpdateTemplateRequest request, IProjectTemplateService templateService) =>
            {
                var result = await templateService.UpdateTemplateAsync(id, request);
                return result != null ? Results.Ok(result) : Results.NotFound();
            }).WithName("UpdateTemplate");

            group.MapDelete("/templates/{id:int}", async (int id, IProjectTemplateService templateService) =>
            {
                var result = await templateService.DeleteTemplateAsync(id);
                return result ? Results.NoContent() : Results.NotFound();
            }).WithName("DeleteTemplate");

            group.MapPost("/templates/{id:int}/members", async (int id, [FromBody] ProjectTemplateMemberViewModel member, IProjectTemplateService templateService) =>
            {
                var result = await templateService.AddMemberAsync(id, member);
                return result ? Results.Ok() : Error.Validation("Failed to add template member.").ToProblemResult();
            }).WithName("AddTemplateMember");

            group.MapPost("/templates/{id:int}/members/{email}", async (int id, string email, [FromBody] ProjectTemplateMemberViewModel member, IProjectTemplateService templateService) =>
            {
                var result = await templateService.AddMemberAsync(id, member);
                return result ? Results.Ok() : Error.Validation("Failed to add template member.").ToProblemResult();
            }).WithName("AddTemplateMemberWithEmail");

            group.MapPut("/templates/{id:int}/members/{email}", async (int id, string email, [FromBody] string role, IProjectTemplateService templateService) =>
            {
                var result = await templateService.UpdateMemberRoleAsync(id, email, role);
                return result ? Results.Ok() : Results.NotFound();
            }).WithName("UpdateTemplateMemberRole");

            group.MapDelete("/templates/{id:int}/members/{email}", async (int id, string email, IProjectTemplateService templateService) =>
            {
                var result = await templateService.RemoveMemberAsync(id, email);
                return result ? Results.Ok() : Results.NotFound();
            }).WithName("RemoveTemplateMember");
        }
    }
}
