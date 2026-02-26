using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TaskTrackerSchema;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services;

public class StatusService(
    UnifiedPlatformDataContext context,
    ICurrentUserService currentUserService,
    IUserService userService,
    IEntraUserService entraUserService) : IStatusService
{
    private static readonly (string Name, string Color, bool IsSystem)[] DefaultStatuses =
    [
        ("To Do", "#64748b", false),
        ("In Progress", "#3b82f6", false),
        ("Completed", "#22c55e", true)
    ];

    public async Task<IEnumerable<StatusDefinitionViewModel>> GetProjectStatusesAsync(int projectId)
    {
        var currentEntraUserId = await GetCurrentEntraUserIdAsync();
        var isProjectMember = await context.TaskTrackerProjectMembers
            .AnyAsync(m => m.ProjectId == projectId && m.EntraUserId == currentEntraUserId && !m.IsDeleted);
        if (!isProjectMember)
        {
            throw new UnauthorizedAccessException("You do not have access to this project's statuses.");
        }

        var statuses = await context.TaskTrackerStatusDefinitions
            .Where(s => s.ProjectId == projectId && !s.IsDeleted)
            .OrderBy(s => s.SortOrder)
            .ToListAsync();

        if (statuses.Count == 0)
        {
            statuses = await SeedDefaultStatusesAsync(projectId, null);
        }

        return statuses.Select(MapToViewModel);
    }

    public async Task<IEnumerable<StatusDefinitionViewModel>> GetPersonalStatusesAsync()
    {
        var entraUserId = await GetCurrentEntraUserIdAsync();

        var statuses = await context.TaskTrackerStatusDefinitions
            .Where(s => s.OwnerEntraUserId == entraUserId && !s.IsDeleted)
            .OrderBy(s => s.SortOrder)
            .ToListAsync();

        if (statuses.Count == 0)
        {
            statuses = await SeedDefaultStatusesAsync(null, entraUserId);
        }

        return statuses.Select(MapToViewModel);
    }

    public async Task<StatusDefinitionViewModel> CreateStatusAsync(CreateStatusRequest request)
    {
        var userEmail = currentUserService.GetCurrentUser();
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        int maxOrder;
        if (request.ProjectId.HasValue)
        {
            maxOrder = await context.TaskTrackerStatusDefinitions
                .Where(s => s.ProjectId == request.ProjectId && !s.IsDeleted)
                .Select(s => (int?)s.SortOrder)
                .MaxAsync() ?? -1;
        }
        else
        {
            var entraUserId = await GetCurrentEntraUserIdAsync();
            maxOrder = await context.TaskTrackerStatusDefinitions
                .Where(s => s.OwnerEntraUserId == entraUserId && !s.IsDeleted)
                .Select(s => (int?)s.SortOrder)
                .MaxAsync() ?? -1;
        }

        var definition = new TaskTrackerStatusDefinition
        {
            ProjectId = request.ProjectId,
            Name = request.Name,
            Color = request.Color,
            SortOrder = maxOrder + 1,
            IsSystem = false,
            CreatedUtc = now,
            CreatedBy = userEmail,
            ModifiedUtc = now,
            ModifiedBy = userEmail,
            IsDeleted = false
        };

        if (request.ProjectId == null)
        {
            definition.OwnerEntraUserId = await GetCurrentEntraUserIdAsync();
        }

        // Ensure "Completed" stays at the end
        TaskTrackerStatusDefinition? completedStatus;
        if (request.ProjectId.HasValue)
        {
            completedStatus = await context.TaskTrackerStatusDefinitions
                .FirstOrDefaultAsync(s => s.ProjectId == request.ProjectId && s.Name == "Completed" && !s.IsDeleted);
        }
        else
        {
            var entraUserId = await GetCurrentEntraUserIdAsync();
            completedStatus = await context.TaskTrackerStatusDefinitions
                .FirstOrDefaultAsync(s => s.OwnerEntraUserId == entraUserId && s.Name == "Completed" && !s.IsDeleted);
        }

        if (completedStatus != null)
        {
            definition.SortOrder = completedStatus.SortOrder;
            completedStatus.SortOrder = maxOrder + 1;
        }

        context.TaskTrackerStatusDefinitions.Add(definition);
        await context.SaveChangesAsync();

        return MapToViewModel(definition);
    }

    public async Task<StatusDefinitionViewModel?> UpdateStatusAsync(int id, UpdateStatusRequest request)
    {
        var status = await GetAccessibleStatusAsync(id);

        if (status == null) return null;

        var previousName = status.Name;
        if (status.IsSystem)
        {
            status.Color = request.Color;
        }
        else
        {
            status.Name = request.Name;
            status.Color = request.Color;
        }

        status.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        status.ModifiedBy = currentUserService.GetCurrentUser();

        if (!status.IsSystem &&
            !string.Equals(previousName, status.Name, StringComparison.Ordinal))
        {
            var statusTasks = GetTasksInStatusScope(status).Where(t => t.Status == previousName);
            await statusTasks.ExecuteUpdateAsync(setters => setters
                .SetProperty(t => t.Status, status.Name)
                .SetProperty(t => t.ModifiedUtc, status.ModifiedUtc)
                .SetProperty(t => t.ModifiedBy, status.ModifiedBy));
        }

        await context.SaveChangesAsync();

        return MapToViewModel(status);
    }

    public async Task<bool> DeleteStatusAsync(int id)
    {
        var status = await GetAccessibleStatusAsync(id);

        if (status == null || status.IsSystem) return false;

        var tasksUsingStatus = await GetTasksInStatusScope(status)
            .AnyAsync(t => t.Status == status.Name);

        if (tasksUsingStatus)
        {
            throw new InvalidOperationException($"Cannot delete status '{status.Name}' because tasks are still using it.");
        }

        status.IsDeleted = true;
        status.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        status.ModifiedBy = currentUserService.GetCurrentUser();

        await context.SaveChangesAsync();
        return true;
    }

    public async Task ReorderProjectStatusesAsync(int projectId, ReorderStatusesRequest request)
    {
        var statuses = await context.TaskTrackerStatusDefinitions
            .Where(s => s.ProjectId == projectId && !s.IsDeleted)
            .ToListAsync();

        var completedStatus = statuses.FirstOrDefault(s => s.Name == "Completed");
        var statusIds = request.StatusIds;

        if (completedStatus != null)
        {
            statusIds = request.StatusIds.Where(id => id != completedStatus.Id)
                .Concat([completedStatus.Id])
                .ToList();
        }

        foreach (var status in statuses)
        {
            var index = statusIds.IndexOf(status.Id);
            if (index >= 0)
            {
                status.SortOrder = index;
            }
        }

        await context.SaveChangesAsync();
    }

    public async Task ReorderPersonalStatusesAsync(ReorderStatusesRequest request)
    {
        var entraUserId = await GetCurrentEntraUserIdAsync();

        var statuses = await context.TaskTrackerStatusDefinitions
            .Where(s => s.OwnerEntraUserId == entraUserId && !s.IsDeleted)
            .ToListAsync();

        var completedStatus = statuses.FirstOrDefault(s => s.Name == "Completed");
        var statusIds = request.StatusIds;

        if (completedStatus != null)
        {
            statusIds = request.StatusIds.Where(id => id != completedStatus.Id)
                .Concat([completedStatus.Id])
                .ToList();
        }

        foreach (var status in statuses)
        {
            var index = statusIds.IndexOf(status.Id);
            if (index >= 0)
            {
                status.SortOrder = index;
            }
        }

        await context.SaveChangesAsync();
    }

    private async Task<List<TaskTrackerStatusDefinition>> SeedDefaultStatusesAsync(int? projectId, int? ownerEntraUserId)
    {
        var userEmail = currentUserService.GetCurrentUser();
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var seeded = new List<TaskTrackerStatusDefinition>();

        for (int i = 0; i < DefaultStatuses.Length; i++)
        {
            var def = DefaultStatuses[i];
            var status = new TaskTrackerStatusDefinition
            {
                ProjectId = projectId,
                OwnerEntraUserId = ownerEntraUserId,
                Name = def.Name,
                Color = def.Color,
                SortOrder = i,
                IsSystem = def.IsSystem,
                CreatedUtc = now,
                CreatedBy = userEmail,
                ModifiedUtc = now,
                ModifiedBy = userEmail,
                IsDeleted = false
            };
            context.TaskTrackerStatusDefinitions.Add(status);
            seeded.Add(status);
        }

        await context.SaveChangesAsync();
        return seeded;
    }

    private static StatusDefinitionViewModel MapToViewModel(TaskTrackerStatusDefinition s)
    {
        return new StatusDefinitionViewModel
        {
            Id = s.Id,
            ProjectId = s.ProjectId,
            Name = s.Name,
            Color = s.Color,
            SortOrder = s.SortOrder,
            IsSystem = s.IsSystem
        };
    }

    private async Task<TaskTrackerStatusDefinition?> GetAccessibleStatusAsync(int id)
    {
        var currentEntraUserId = await GetCurrentEntraUserIdAsync();

        return await context.TaskTrackerStatusDefinitions
            .FirstOrDefaultAsync(s =>
                s.Id == id &&
                !s.IsDeleted &&
                (
                    s.OwnerEntraUserId == currentEntraUserId ||
                    (s.ProjectId != null && context.TaskTrackerProjectMembers.Any(pm =>
                        pm.ProjectId == s.ProjectId &&
                        pm.EntraUserId == currentEntraUserId &&
                        !pm.IsDeleted))
                ));
    }

    private IQueryable<TaskTrackerTask> GetTasksInStatusScope(TaskTrackerStatusDefinition status)
    {
        if (status.ProjectId.HasValue)
        {
            return context.TaskTrackerTasks.Where(t => !t.IsDeleted && t.ProjectId == status.ProjectId);
        }

        return context.TaskTrackerTasks.Where(t =>
            !t.IsDeleted &&
            t.ProjectId == null &&
            t.OwnerEntraUserId == status.OwnerEntraUserId);
    }

    private async Task<int> GetCurrentEntraUserIdAsync()
    {
        var username = currentUserService.GetCurrentUser();
        var userId = currentUserService.GetCurrentUserId();

        if (userId == username)
        {
            userId = await userService.GetUserIdAsync(username) ?? userId;
        }

        var userDetails = await userService.GetUserDetailsAsync(username);
        var userEmail = userDetails?.Email ?? username;
        var displayName = userDetails?.DisplayName ?? username;

        var entraUser = await entraUserService.GetOrCreateUserAsync(userId, userEmail, displayName);
        return entraUser.Id;
    }
}
