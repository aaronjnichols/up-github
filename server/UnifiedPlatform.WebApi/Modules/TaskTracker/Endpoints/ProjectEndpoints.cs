using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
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

            group.MapPost("/projects", async (ProjectViewModel project, IProjectService projectService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                var result = await projectService.CreateProjectAsync(project);
                if (result == null)
                {
                    return Error.Validation("Failed to create project.").ToProblemResult();
                }
                var username = currentUserService.GetCurrentUser();
                await notificationService.NotifyProjectCreatedAsync(result, username);
                return Results.Created($"{module.RootPath}/projects/{result.Id}", result);
            }).WithName("CreateProject");

            group.MapPut("/projects/{id:int}", async (int id, ProjectViewModel project, IProjectService projectService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                try
                {
                    await projectService.EnsureProjectAdminAsync(id);
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Forbid();
                }

                var result = await projectService.UpdateProjectAsync(id, project);
                if (result == null) return Results.NotFound();

                var username = currentUserService.GetCurrentUser();
                await notificationService.NotifyProjectUpdatedAsync(result, username);

                return Results.Ok(result);
            }).WithName("UpdateProject");

            group.MapDelete("/projects/{id:int}", async (int id, IProjectService projectService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                var result = await projectService.DeleteProjectAsync(id);
                if (!result) return Results.NotFound();

                var username = currentUserService.GetCurrentUser();
                await notificationService.NotifyProjectDeletedAsync(id, username);

                return Results.NoContent();
            }).WithName("DeleteProject");

            group.MapPost("/projects/reorder", async ([FromBody] List<int> projectIds, IProjectService projectService) =>
            {
                await projectService.ReorderProjectsAsync(projectIds);
                return Results.NoContent();
            }).WithName("ReorderProjects");

            group.MapGet("/projects/{id:int}/tasks", async (int id, ITaskService taskService) =>
            {
                return Results.Ok(await taskService.GetTasksWithMetadataAsync(id));
            }).WithName("GetProjectTasks");

            group.MapPost("/projects/{id:int}/members", async (int id, [FromBody] ProjectMemberViewModel member, IProjectService projectService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService, UnifiedPlatformDataContext dbContext) =>
            {
                await projectService.AddMemberAsync(id, member);

                var updatedProject = await projectService.GetProjectByIdAsync(id);
                if (updatedProject != null)
                {
                    var username = currentUserService.GetCurrentUser();
                    var signalRId = await ResolveSignalRUserId(dbContext, member.User.Email);
                    await notificationService.NotifyProjectMemberAddedAsync(id, updatedProject, signalRId, username);
                }

                return Results.NoContent();
            }).WithName("AddProjectMember");

            group.MapPut("/projects/{id:int}/members/{email}", async (int id, string email, [FromBody] string role, IProjectService projectService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                await projectService.UpdateMemberRoleAsync(id, email, role);

                var updatedProject = await projectService.GetProjectByIdAsync(id);
                if (updatedProject != null)
                {
                    var username = currentUserService.GetCurrentUser();
                    await notificationService.NotifyProjectMemberRoleUpdatedAsync(id, updatedProject, username);
                }

                return Results.NoContent();
            }).WithName("UpdateProjectMemberRole");

            group.MapDelete("/projects/{id:int}/members/{email}", async (int id, string email, IProjectService projectService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService, UnifiedPlatformDataContext dbContext) =>
            {
                var signalRId = await ResolveSignalRUserId(dbContext, email);

                await projectService.RemoveMemberAsync(id, email);

                var updatedProject = await projectService.GetProjectByIdAsync(id);
                if (updatedProject != null)
                {
                    var username = currentUserService.GetCurrentUser();
                    await notificationService.NotifyProjectMemberRemovedAsync(id, updatedProject, signalRId, username);
                }

                return Results.NoContent();
            }).WithName("RemoveProjectMember");
        }

        private static async Task<string?> ResolveSignalRUserId(UnifiedPlatformDataContext dbContext, string email)
        {
            var entraUser = await dbContext.EntraUsers
                .FirstOrDefaultAsync(u => u.Email == email || u.UserPrincipalName == email);

            if (entraUser?.UserPrincipalName == null) return null;

            var upn = entraUser.UserPrincipalName;
            var atIndex = upn.IndexOf('@');
            return atIndex > 0 ? upn[..atIndex] : upn;
        }
    }
}
