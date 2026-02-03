using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TaskTrackerSchema;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services;

public class TaskListColumnService(
    UnifiedPlatformDataContext context,
    ICurrentUserService currentUserService,
    IUserService userService,
    IEntraUserService entraUserService,
    ICustomFieldService customFieldService) : ITaskListColumnService
{
    private static readonly List<(string Key, string Label, bool IsVisible)> SystemColumns =
    [
        ("system:Id", "ID", false),
        ("system:Title", "Title", true),
        ("system:Project", "Project", false),
        ("system:Status", "Status", true),
        ("system:Priority", "Priority", true),
        ("system:AssignedTo", "Assigned To", true),
        ("system:DueDate", "Due Date", true),
        ("system:Description", "Description", false),
        ("system:CreatedBy", "Created By", false),
        ("system:CreatedUtc", "Created", false),
        ("system:QuickComplete", "Quick Complete", true)
    ];

    private static readonly HashSet<string> SystemColumnKeys = SystemColumns
        .Select(c => c.Key)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    public async Task<List<TaskListColumnViewModel>> GetColumnsAsync(int projectId)
    {
        var config = await context.TaskTrackerProjectTaskListColumnConfigs
            .Where(c => c.ProjectId == projectId && !c.IsDeleted)
            .OrderBy(c => c.SortOrder)
            .ToListAsync();

        if (config.Count == 0)
        {
            return await GetDefaultColumnsAsync(projectId);
        }

        var customFields = await customFieldService.GetProjectCustomFieldsAsync(projectId);
        var customFieldLabels = customFields.ToDictionary(f => $"custom:{f.Id}", f => f.Label);

        var result = config
            .OrderBy(c => c.SortOrder)
            .Select(c => new TaskListColumnViewModel
            {
                ColumnKey = c.ColumnKey,
                Label = GetColumnLabel(c.ColumnKey, customFieldLabels),
                ColumnType = c.ColumnKey.StartsWith("system:", StringComparison.OrdinalIgnoreCase) ? "System" : "Custom",
                IsVisible = c.IsVisible,
                SortOrder = c.SortOrder
            })
            .ToList();

        // Add any missing system columns
        var existingKeys = result.Select(r => r.ColumnKey).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var nextSortOrder = result.Any() ? result.Max(r => r.SortOrder) + 1 : 0;

        foreach (var (key, label, isVisible) in SystemColumns)
        {
            if (!existingKeys.Contains(key))
            {
                result.Add(new TaskListColumnViewModel
                {
                    ColumnKey = key,
                    Label = label,
                    ColumnType = "System",
                    IsVisible = isVisible,
                    SortOrder = nextSortOrder++
                });
                existingKeys.Add(key);
            }
        }

        foreach (var field in customFields)
        {
            var key = $"custom:{field.Id}";
            if (!existingKeys.Contains(key))
            {
                result.Add(new TaskListColumnViewModel
                {
                    ColumnKey = key,
                    Label = field.Label,
                    ColumnType = "Custom",
                    IsVisible = false,
                    SortOrder = nextSortOrder++
                });
                existingKeys.Add(key);
            }
        }

        return result;
    }

    public async Task<Result<List<TaskListColumnViewModel>>> SaveColumnsAsync(int projectId, List<TaskListColumnViewModel> columns)
    {
        var columnKeys = columns.Select(c => c.ColumnKey).ToList();
        if (columnKeys.Count != columnKeys.Distinct(StringComparer.OrdinalIgnoreCase).Count())
        {
            var duplicate = columnKeys
                .GroupBy(k => k, StringComparer.OrdinalIgnoreCase)
                .First(g => g.Count() > 1)
                .Key;
            return Result<List<TaskListColumnViewModel>>.Failure(Error.Validation($"Duplicate column key: {duplicate}"));
        }

        var sortOrders = columns.Select(c => c.SortOrder).OrderBy(s => s).ToList();
        for (var i = 0; i < sortOrders.Count; i++)
        {
            if (sortOrders[i] != i)
            {
                return Result<List<TaskListColumnViewModel>>.Failure(Error.Validation($"Sort order must be sequential starting from 0. Expected {i}, got {sortOrders[i]}"));
            }
        }

        var customFieldKeys = columns
            .Where(c => c.ColumnKey.StartsWith("custom:", StringComparison.OrdinalIgnoreCase))
            .Select(c => c.ColumnKey)
            .ToList();

        if (customFieldKeys.Count > 0)
        {
            var customFieldIds = customFieldKeys
                .Select(k => int.TryParse(k.Replace("custom:", string.Empty, StringComparison.OrdinalIgnoreCase), out var id) ? id : -1)
                .Where(id => id > 0)
                .ToList();

            var existingCustomFields = await context.TaskTrackerCustomFieldDefinitions
                .Where(f => f.ProjectId == projectId && customFieldIds.Contains(f.Id) && !f.IsDeleted)
                .Select(f => f.Id)
                .ToListAsync();

            var invalidIds = customFieldIds.Except(existingCustomFields).ToList();
            if (invalidIds.Count > 0)
            {
                return Result<List<TaskListColumnViewModel>>.Failure(Error.Validation($"Custom field not found or does not belong to project: custom:{invalidIds[0]}"));
            }
        }

        var systemKeys = columns
            .Where(c => c.ColumnKey.StartsWith("system:", StringComparison.OrdinalIgnoreCase))
            .Select(c => c.ColumnKey)
            .ToList();

        var invalidSystemKeys = systemKeys
            .Where(k => !SystemColumnKeys.Contains(k))
            .ToList();

        if (invalidSystemKeys.Count > 0)
        {
            return Result<List<TaskListColumnViewModel>>.Failure(Error.Validation($"Invalid system column key: {invalidSystemKeys[0]}"));
        }

        var existingConfig = await context.TaskTrackerProjectTaskListColumnConfigs
            .Where(c => c.ProjectId == projectId && !c.IsDeleted)
            .ToListAsync();

        var userEmail = currentUserService.GetCurrentUser();
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        foreach (var config in existingConfig)
        {
            config.IsDeleted = true;
            config.ModifiedUtc = now;
            config.ModifiedBy = userEmail;
        }

        foreach (var column in columns)
        {
            context.TaskTrackerProjectTaskListColumnConfigs.Add(new TaskTrackerProjectTaskListColumnConfig
            {
                ProjectId = projectId,
                ColumnKey = column.ColumnKey,
                IsVisible = column.IsVisible,
                SortOrder = column.SortOrder,
                CreatedUtc = now,
                CreatedBy = userEmail,
                ModifiedUtc = now,
                ModifiedBy = userEmail,
                IsDeleted = false
            });
        }

        await context.SaveChangesAsync();

        return Result<List<TaskListColumnViewModel>>.Success(await GetColumnsAsync(projectId));
    }

    public async Task<List<TaskListColumnViewModel>> ResetColumnsAsync(int projectId)
    {
        var existingConfig = await context.TaskTrackerProjectTaskListColumnConfigs
            .Where(c => c.ProjectId == projectId && !c.IsDeleted)
            .ToListAsync();

        var userEmail = currentUserService.GetCurrentUser();
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        foreach (var config in existingConfig)
        {
            config.IsDeleted = true;
            config.ModifiedUtc = now;
            config.ModifiedBy = userEmail;
        }

        await context.SaveChangesAsync();

        return await GetDefaultColumnsAsync(projectId);
    }

    private async Task<List<TaskListColumnViewModel>> GetDefaultColumnsAsync(int projectId)
    {
        var columns = new List<TaskListColumnViewModel>();
        var sortOrder = 0;

        foreach (var (key, label, isVisible) in SystemColumns)
        {
            columns.Add(new TaskListColumnViewModel
            {
                ColumnKey = key,
                Label = label,
                ColumnType = "System",
                IsVisible = isVisible,
                SortOrder = sortOrder++
            });
        }

        var customFields = await customFieldService.GetProjectCustomFieldsAsync(projectId);
        foreach (var field in customFields)
        {
            columns.Add(new TaskListColumnViewModel
            {
                ColumnKey = $"custom:{field.Id}",
                Label = field.Label,
                ColumnType = "Custom",
                IsVisible = false,
                SortOrder = sortOrder++
            });
        }

        return columns;
    }

    private static string GetColumnLabel(string columnKey, Dictionary<string, string> customFieldLabels)
    {
        var systemLabel = SystemColumns.FirstOrDefault(c => c.Key.Equals(columnKey, StringComparison.OrdinalIgnoreCase)).Label;
        if (!string.IsNullOrWhiteSpace(systemLabel))
        {
            return systemLabel;
        }

        if (customFieldLabels.TryGetValue(columnKey, out var customLabel))
        {
            return customLabel;
        }

        return columnKey;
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

    public async Task<List<TaskListColumnViewModel>> GetPersonalColumnsAsync()
    {
        var entraUserId = await GetCurrentEntraUserIdAsync();

        var config = await context.TaskTrackerProjectTaskListColumnConfigs
            .Where(c => c.OwnerEntraUserId == entraUserId && !c.IsDeleted)
            .OrderBy(c => c.SortOrder)
            .ToListAsync();

        if (config.Count == 0)
        {
            return await GetDefaultPersonalColumnsAsync();
        }

        var customFields = await customFieldService.GetPersonalCustomFieldsAsync();
        var customFieldLabels = customFields.ToDictionary(f => $"custom:{f.Id}", f => f.Label);

        var result = config
            .OrderBy(c => c.SortOrder)
            .Select(c => new TaskListColumnViewModel
            {
                ColumnKey = c.ColumnKey,
                Label = GetColumnLabel(c.ColumnKey, customFieldLabels),
                ColumnType = c.ColumnKey.StartsWith("system:", StringComparison.OrdinalIgnoreCase) ? "System" : "Custom",
                IsVisible = c.IsVisible,
                SortOrder = c.SortOrder
            })
            .ToList();

        // Add any missing system columns
        var existingKeys = result.Select(r => r.ColumnKey).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var nextSortOrder = result.Any() ? result.Max(r => r.SortOrder) + 1 : 0;

        foreach (var (key, label, isVisible) in SystemColumns)
        {
            if (!existingKeys.Contains(key))
            {
                result.Add(new TaskListColumnViewModel
                {
                    ColumnKey = key,
                    Label = label,
                    ColumnType = "System",
                    // For personal tasks, we want Project visible by default if it's newly added
                    IsVisible = key == "system:Project" ? true : isVisible,
                    SortOrder = nextSortOrder++
                });
                existingKeys.Add(key);
            }
        }

        foreach (var field in customFields)
        {
            var key = $"custom:{field.Id}";
            if (!existingKeys.Contains(key))
            {
                result.Add(new TaskListColumnViewModel
                {
                    ColumnKey = key,
                    Label = field.Label,
                    ColumnType = "Custom",
                    IsVisible = false,
                    SortOrder = nextSortOrder++
                });
                existingKeys.Add(key);
            }
        }

        return result;
    }

    public async Task<Result<List<TaskListColumnViewModel>>> SavePersonalColumnsAsync(List<TaskListColumnViewModel> columns)
    {
        var columnKeys = columns.Select(c => c.ColumnKey).ToList();
        if (columnKeys.Count != columnKeys.Distinct(StringComparer.OrdinalIgnoreCase).Count())
        {
            var duplicate = columnKeys
                .GroupBy(k => k, StringComparer.OrdinalIgnoreCase)
                .First(g => g.Count() > 1)
                .Key;
            return Result<List<TaskListColumnViewModel>>.Failure(Error.Validation($"Duplicate column key: {duplicate}"));
        }

        var sortOrders = columns.Select(c => c.SortOrder).OrderBy(s => s).ToList();
        for (var i = 0; i < sortOrders.Count; i++)
        {
            if (sortOrders[i] != i)
            {
                return Result<List<TaskListColumnViewModel>>.Failure(Error.Validation($"Sort order must be sequential starting from 0. Expected {i}, got {sortOrders[i]}"));
            }
        }

        var customFieldKeys = columns
            .Where(c => c.ColumnKey.StartsWith("custom:", StringComparison.OrdinalIgnoreCase))
            .Select(c => c.ColumnKey)
            .ToList();

        var entraUserId = await GetCurrentEntraUserIdAsync();

        if (customFieldKeys.Count > 0)
        {
            var customFieldIds = customFieldKeys
                .Select(k => int.TryParse(k.Replace("custom:", string.Empty, StringComparison.OrdinalIgnoreCase), out var id) ? id : -1)
                .Where(id => id > 0)
                .ToList();

            var existingCustomFields = await context.TaskTrackerCustomFieldDefinitions
                .Where(f => f.OwnerEntraUserId == entraUserId && customFieldIds.Contains(f.Id) && !f.IsDeleted)
                .Select(f => f.Id)
                .ToListAsync();

            var invalidIds = customFieldIds.Except(existingCustomFields).ToList();
            if (invalidIds.Count > 0)
            {
                return Result<List<TaskListColumnViewModel>>.Failure(Error.Validation($"Custom field not found or does not belong to user: custom:{invalidIds[0]}"));
            }
        }

        var systemKeys = columns
            .Where(c => c.ColumnKey.StartsWith("system:", StringComparison.OrdinalIgnoreCase))
            .Select(c => c.ColumnKey)
            .ToList();

        var invalidSystemKeys = systemKeys
            .Where(k => !SystemColumnKeys.Contains(k))
            .ToList();

        if (invalidSystemKeys.Count > 0)
        {
            return Result<List<TaskListColumnViewModel>>.Failure(Error.Validation($"Invalid system column key: {invalidSystemKeys[0]}"));
        }

        var existingConfig = await context.TaskTrackerProjectTaskListColumnConfigs
            .Where(c => c.OwnerEntraUserId == entraUserId && !c.IsDeleted)
            .ToListAsync();

        var userEmail = currentUserService.GetCurrentUser();
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        foreach (var config in existingConfig)
        {
            config.IsDeleted = true;
            config.ModifiedUtc = now;
            config.ModifiedBy = userEmail;
        }

        foreach (var column in columns)
        {
            context.TaskTrackerProjectTaskListColumnConfigs.Add(new TaskTrackerProjectTaskListColumnConfig
            {
                OwnerEntraUserId = entraUserId,
                ColumnKey = column.ColumnKey,
                IsVisible = column.IsVisible,
                SortOrder = column.SortOrder,
                CreatedUtc = now,
                CreatedBy = userEmail,
                ModifiedUtc = now,
                ModifiedBy = userEmail,
                IsDeleted = false
            });
        }

        await context.SaveChangesAsync();

        return Result<List<TaskListColumnViewModel>>.Success(await GetPersonalColumnsAsync());
    }

    public async Task<List<TaskListColumnViewModel>> ResetPersonalColumnsAsync()
    {
        var entraUserId = await GetCurrentEntraUserIdAsync();

        var existingConfig = await context.TaskTrackerProjectTaskListColumnConfigs
            .Where(c => c.OwnerEntraUserId == entraUserId && !c.IsDeleted)
            .ToListAsync();

        var userEmail = currentUserService.GetCurrentUser();
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        foreach (var config in existingConfig)
        {
            config.IsDeleted = true;
            config.ModifiedUtc = now;
            config.ModifiedBy = userEmail;
        }

        await context.SaveChangesAsync();

        return await GetDefaultPersonalColumnsAsync();
    }

    private async Task<List<TaskListColumnViewModel>> GetDefaultPersonalColumnsAsync()
    {
        var columns = new List<TaskListColumnViewModel>();
        var sortOrder = 0;

        foreach (var (key, label, isVisible) in SystemColumns)
        {
            columns.Add(new TaskListColumnViewModel
            {
                ColumnKey = key,
                Label = label,
                ColumnType = "System",
                IsVisible = key == "system:Project" ? true : isVisible,
                SortOrder = sortOrder++
            });
        }

        var customFields = await customFieldService.GetPersonalCustomFieldsAsync();
        foreach (var field in customFields)
        {
            columns.Add(new TaskListColumnViewModel
            {
                ColumnKey = $"custom:{field.Id}",
                Label = field.Label,
                ColumnType = "Custom",
                IsVisible = false,
                SortOrder = sortOrder++
            });
        }

        return columns;
    }
}
