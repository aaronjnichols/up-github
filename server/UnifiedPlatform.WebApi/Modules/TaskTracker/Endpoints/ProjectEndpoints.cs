using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints
{
    public static class ProjectEndpoints
    {
        public static void AddProjectEndpoints(this WebApplication app, IModule module)
        {
            var group = app.MapGroup(module.RootPath).WithTags("Projects");

            group.MapGet("/projects", async (IProjectService projectService) =>
            {
                return Results.Ok(await projectService.GetMyProjectsAsync());
            }).WithName("GetMyProjects");

            group.MapGet("/projects/{id:int}", async (int id, IProjectService projectService) =>
            {
                var project = await projectService.GetProjectByIdAsync(id);
                return project != null ? Results.Ok(project) : Results.NotFound();
            }).WithName("GetProjectById");

            group.MapPost("/projects", async (ProjectViewModel project, IProjectService projectService) =>
            {
                var result = await projectService.CreateProjectAsync(project);
                if (result == null)
                {
                    return Results.BadRequest("Failed to create project.");
                }
                return Results.Created($"{module.RootPath}/projects/{result.Id}", result);
            }).WithName("CreateProject");

            group.MapPut("/projects/{id:int}", async (int id, ProjectViewModel project, IProjectService projectService) =>
            {
                var result = await projectService.UpdateProjectAsync(id, project);
                return result != null ? Results.Ok(result) : Results.NotFound();
            }).WithName("UpdateProject");

            group.MapDelete("/projects/{id:int}", async (int id, IProjectService projectService) =>
            {
                var result = await projectService.DeleteProjectAsync(id);
                return result ? Results.NoContent() : Results.NotFound();
            }).WithName("DeleteProject");

            group.MapGet("/projects/{id:int}/tasks", async (int id, ITaskService taskService) =>
            {
                return Results.Ok(await taskService.GetTasksWithMetadataAsync(id));
            }).WithName("GetProjectTasks");

            group.MapPost("/projects/{id:int}/members", async (int id, [FromBody] ProjectMemberViewModel member, IProjectService projectService) =>
            {
                await projectService.AddMemberAsync(id, member);
                return Results.NoContent();
            }).WithName("AddProjectMember");

            group.MapPut("/projects/{id:int}/members/{email}", async (int id, string email, [FromBody] string role, IProjectService projectService) =>
            {
                await projectService.UpdateMemberRoleAsync(id, email, role);
                return Results.NoContent();
            }).WithName("UpdateProjectMemberRole");

            group.MapDelete("/projects/{id:int}/members/{email}", async (int id, string email, IProjectService projectService) =>
            {
                await projectService.RemoveMemberAsync(id, email);
                return Results.NoContent();
            }).WithName("RemoveProjectMember");
        }
    }
}
