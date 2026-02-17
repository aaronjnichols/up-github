using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;

using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TaskTrackerSchema;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services
{
    public class TaskService(
        UnifiedPlatformDataContext context,
        ICurrentUserService currentUserService,
        IUserService userService,
        IEntraUserService entraUserService,
        ICustomFieldService customFieldService,
        ITaskListColumnService taskListColumnService) : ITaskService
    {
        public async Task<IEnumerable<TaskViewModel>> GetMyTasksAsync()
        {
            var entraUserId = await GetCurrentEntraUserIdAsync();

            var tasks = await context.TaskTrackerTasks
                .Include(t => t.Project)
                .Include(t => t.OwnerEntraUser)
                .Include(t => t.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.TaskTrackerTaskTags).ThenInclude(tt => tt.Tag).ThenInclude(tag => tag.OwnerEntraUser)
                .Where(t => !t.IsDeleted && (
                    (t.OwnerEntraUserId == entraUserId && t.ProjectId == null) ||
                    t.TaskTrackerTaskAssignees.Any(a => a.EntraUserId == entraUserId)
                ))
                .OrderBy(t => t.DueDate ?? DateTime.MaxValue)
                .ToListAsync();

            var viewModels = new List<TaskViewModel>();
            foreach (var task in tasks)
            {
                viewModels.Add(await MapToViewModelAsync(task));
            }

            return viewModels;
        }

        public async Task<TaskViewModel?> GetTaskByIdAsync(int id)
        {
            var task = await context.TaskTrackerTasks
                .Include(t => t.Project)
                .Include(t => t.OwnerEntraUser)
                .Include(t => t.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.TaskTrackerTaskTags).ThenInclude(tt => tt.Tag).ThenInclude(tag => tag.OwnerEntraUser)
                .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);

            return task != null ? await MapToViewModelAsync(task) : null;
        }

        public async Task<TaskViewModel> CreateTaskAsync(TaskViewModel model)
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
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var task = new TaskTrackerTask
            {
                ProjectId = model.ProjectId,
                OwnerEntraUserId = entraUser.Id,
                Title = model.Title,
                Description = model.Description,
                DueDate = model.DueDate,
                Priority = model.Priority,
                Status = model.Status,
                CreatedUtc = now,
                CreatedBy = userEmail,
                ModifiedUtc = now,
                ModifiedBy = userEmail,
                IsDeleted = false
            };

            context.TaskTrackerTasks.Add(task);
            await context.SaveChangesAsync();

            await RecordHistoryAsync(task.Id, "Created", null, null, null);

            if (model.CustomFieldValues.Count > 0)
            {
                if (model.ProjectId.HasValue)
                {
                    var fields = await customFieldService.GetProjectCustomFieldsAsync(model.ProjectId.Value);
                    customFieldService.ValidateRequiredFields(model.ProjectId.Value, model.CustomFieldValues, fields);
                    await customFieldService.SetTaskCustomFieldValuesAsync(task.Id, model.CustomFieldValues);
                }
                else
                {
                    var fields = await customFieldService.GetPersonalCustomFieldsAsync();
                    customFieldService.ValidateRequiredPersonalFields(model.CustomFieldValues, fields);
                    await customFieldService.SetTaskCustomFieldValuesAsync(task.Id, model.CustomFieldValues);
                }
            }

            if (model.Assignees.Count > 0)
            {
                await AddAssigneesAsync(task.Id, model.Assignees);
            }

            if (model.Tags.Count > 0)
            {
                await AddTagsAsync(task.Id, model.Tags);
            }

            await context.SaveChangesAsync();

            var savedTask = await context.TaskTrackerTasks
                .Include(t => t.Project)
                .Include(t => t.OwnerEntraUser)
                .Include(t => t.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.TaskTrackerTaskTags).ThenInclude(tt => tt.Tag).ThenInclude(tag => tag.OwnerEntraUser)
                .FirstAsync(t => t.Id == task.Id);

            return await MapToViewModelAsync(savedTask);
        }

        public async Task<TaskViewModel?> UpdateTaskAsync(int id, TaskViewModel model)
        {
            var task = await context.TaskTrackerTasks
                .Include(t => t.Project)
                .Include(t => t.OwnerEntraUser)
                .Include(t => t.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.TaskTrackerTaskTags).ThenInclude(tt => tt.Tag)
                .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);

            if (task == null) return null;

            var userEmail = currentUserService.GetCurrentUser();
            var entraUserId = await GetCurrentEntraUserIdAsync();

            if (task.ProjectId != model.ProjectId && task.ProjectId != null)
            {
                var currentMember = await context.TaskTrackerProjectMembers
                    .FirstOrDefaultAsync(m => m.ProjectId == task.ProjectId && m.EntraUserId == entraUserId && !m.IsDeleted);

                if (currentMember != null && currentMember.Role == "User")
                {
                    throw new UnauthorizedAccessException("Only project admins can reassign tasks to different projects.");
                }
            }

            // Record property changes before updating the task object
            if (task.Title != model.Title) await RecordHistoryAsync(id, "SetProperty", "Title", task.Title, model.Title);
            if (task.Description != model.Description) await RecordHistoryAsync(id, "SetProperty", "Description", task.Description, model.Description);
            if (task.DueDate?.Date != model.DueDate?.Date) await RecordHistoryAsync(id, "SetProperty", "DueDate", task.DueDate?.ToString("yyyy-MM-dd"), model.DueDate?.ToString("yyyy-MM-dd"));
            if (task.Priority != model.Priority) await RecordHistoryAsync(id, "SetProperty", "Priority", task.Priority, model.Priority);

            if (task.Status != model.Status)
            {
                if (model.Status == "Completed")
                    await RecordHistoryAsync(id, "Completed", null, null, null);
                else if (task.Status == "Completed")
                    await RecordHistoryAsync(id, "Uncompleted", null, null, null);
                else
                    await RecordHistoryAsync(id, "SetProperty", "Status", task.Status, model.Status);
            }

            if (task.ProjectId != model.ProjectId)
            {
                var oldProjectName = task.Project?.Name ?? "Personal";
                var newProjectName = model.ProjectId.HasValue
                    ? await context.TaskTrackerProjects.Where(p => p.Id == model.ProjectId).Select(p => p.Name).FirstOrDefaultAsync()
                    : "Personal";
                await RecordHistoryAsync(id, "SetProperty", "ProjectId", oldProjectName, newProjectName);
            }

            task.ProjectId = model.ProjectId;
            task.Title = model.Title;
            task.Description = model.Description;
            task.DueDate = model.DueDate;
            task.Priority = model.Priority;
            task.Status = model.Status;
            task.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            task.ModifiedBy = userEmail;

            if (model.ProjectId.HasValue)
            {
                var fields = await customFieldService.GetProjectCustomFieldsAsync(model.ProjectId.Value);
                customFieldService.ValidateRequiredFields(model.ProjectId.Value, model.CustomFieldValues, fields);
                await customFieldService.SetTaskCustomFieldValuesAsync(id, model.CustomFieldValues);
            }
            else
            {
                var fields = await customFieldService.GetPersonalCustomFieldsAsync();
                customFieldService.ValidateRequiredPersonalFields(model.CustomFieldValues, fields);
                await customFieldService.SetTaskCustomFieldValuesAsync(id, model.CustomFieldValues);
            }

            if (model.Status == "Completed" && task.CompletedAt == null)
            {
                task.CompletedAt = DateTime.UtcNow;
                task.CompletedBy = userEmail;
            }
            else if (model.Status != "Completed")
            {
                task.CompletedAt = null;
                task.CompletedBy = null;
            }

            // Ensure assignees are valid for the project
            if (model.ProjectId == null)
            {
                model.Assignees.Clear();
            }
            else
            {
                var projectMemberEmails = await context.TaskTrackerProjectMembers
                    .Where(m => m.ProjectId == model.ProjectId && !m.IsDeleted && m.EntraUser != null)
                    .Select(m => m.EntraUser!.Email.ToLower())
                    .ToListAsync();

                model.Assignees = model.Assignees
                    .Where(a => projectMemberEmails.Contains(a.User.Email.ToLower()))
                    .ToList();
            }

            // Assignees
            var currentAssignees = task.TaskTrackerTaskAssignees.ToList();
            foreach (var a in currentAssignees)
            {
                if (!model.Assignees.Any(ma => ma.User.Email == a.EntraUser.Email))
                {
                    await RecordHistoryAsync(id, "RemoveAssignee", null, a.EntraUser.Email, null);
                    context.TaskTrackerTaskAssignees.Remove(a);
                }
            }

            foreach (var ma in model.Assignees)
            {
                if (!currentAssignees.Any(ca => ca.EntraUser.Email == ma.User.Email))
                {
                    var assigneeEntraUser = await entraUserService.GetOrCreateUserAsync(ma.User.Id, ma.User.Email, ma.User.DisplayName);
                    context.TaskTrackerTaskAssignees.Add(new TaskTrackerTaskAssignee
                    {
                        TaskId = id,
                        EntraUserId = assigneeEntraUser.Id,
                        CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                        CreatedBy = userEmail,
                        ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                        ModifiedBy = userEmail,
                        IsDeleted = false
                    });
                    await RecordHistoryAsync(id, "AddAssignee", null, null, ma.User.Email);
                }
            }

            // Tags
            var currentTaskTags = task.TaskTrackerTaskTags.ToList();
            foreach (var tt in currentTaskTags)
            {
                if (!model.Tags.Any(mt => mt.Id == tt.TagId))
                {
                    await RecordHistoryAsync(id, "RemoveTag", null, tt.Tag.Name, null);
                    context.TaskTrackerTaskTags.Remove(tt);
                }
            }

            foreach (var mt in model.Tags)
            {
                if (!currentTaskTags.Any(ctt => ctt.TagId == mt.Id))
                {
                    context.TaskTrackerTaskTags.Add(new TaskTrackerTaskTag
                    {
                        TaskId = id,
                        TagId = mt.Id,
                        CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                        CreatedBy = userEmail,
                        ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                        ModifiedBy = userEmail,
                        IsDeleted = false
                    });
                    var tagName = await context.TaskTrackerTags.Where(t => t.Id == mt.Id).Select(t => t.Name).FirstOrDefaultAsync();
                    await RecordHistoryAsync(id, "AddTag", null, null, tagName);
                }
            }

            await context.SaveChangesAsync();

            return await GetTaskByIdAsync(id);
        }

        public async Task<bool> DeleteTaskAsync(int id)
        {
            var task = await context.TaskTrackerTasks.FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);
            if (task == null) return false;

            task.IsDeleted = true;
            task.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            task.ModifiedBy = currentUserService.GetCurrentUser();

            await RecordHistoryAsync(id, "Deleted", null, null, null);

            await context.SaveChangesAsync();
            return true;
        }

        public async Task<TaskViewModel?> CompleteTaskAsync(int id)
        {
            var task = await context.TaskTrackerTasks
                .Include(t => t.OwnerEntraUser)
                .Include(t => t.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.TaskTrackerTaskTags).ThenInclude(tt => tt.Tag).ThenInclude(tag => tag.OwnerEntraUser)
                .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);
            if (task == null) return null;

            var userEmail = currentUserService.GetCurrentUser();
            task.Status = "Completed";
            task.CompletedAt = DateTime.UtcNow;
            task.CompletedBy = userEmail;
            task.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            task.ModifiedBy = userEmail;

            await RecordHistoryAsync(id, "Completed", null, null, null);

            await context.SaveChangesAsync();
            return await MapToViewModelAsync(task);
        }

        public async Task<TaskViewModel?> UncompleteTaskAsync(int id)
        {
            var task = await context.TaskTrackerTasks
                .Include(t => t.OwnerEntraUser)
                .Include(t => t.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.TaskTrackerTaskTags).ThenInclude(tt => tt.Tag).ThenInclude(tag => tag.OwnerEntraUser)
                .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);
            if (task == null) return null;

            var userEmail = currentUserService.GetCurrentUser();
            task.Status = "To Do";
            task.CompletedAt = null;
            task.CompletedBy = null;
            task.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            task.ModifiedBy = userEmail;

            await RecordHistoryAsync(id, "Uncompleted", null, null, null);

            await context.SaveChangesAsync();
            return await MapToViewModelAsync(task);
        }

        public async Task AddAssigneesAsync(int taskId, IEnumerable<TaskAssigneeViewModel> assignees)
        {
            var task = await context.TaskTrackerTasks.FirstOrDefaultAsync(t => t.Id == taskId && !t.IsDeleted);
            if (task == null) return;

            var userEmail = currentUserService.GetCurrentUser();
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            // personal tasks cannot have assignees
            if (task.ProjectId == null) return;

            var projectMemberEmails = await context.TaskTrackerProjectMembers
                .Where(m => m.ProjectId == task.ProjectId && !m.IsDeleted && m.EntraUser != null)
                .Select(m => m.EntraUser!.Email.ToLower())
                .ToListAsync();

            foreach (var assignee in assignees)
            {
                if (!projectMemberEmails.Contains(assignee.User.Email.ToLower()))
                {
                    continue;
                }

                var entraUser = await entraUserService.GetOrCreateUserAsync(assignee.User.Id, assignee.User.Email, assignee.User.DisplayName);

                var exists = await context.TaskTrackerTaskAssignees.AnyAsync(a => a.TaskId == taskId && a.EntraUserId == entraUser.Id);
                if (!exists)
                {
                    context.TaskTrackerTaskAssignees.Add(new TaskTrackerTaskAssignee
                    {
                        TaskId = taskId,
                        EntraUserId = entraUser.Id,
                        CreatedUtc = now,
                        CreatedBy = userEmail,
                        ModifiedUtc = now,
                        ModifiedBy = userEmail,
                        IsDeleted = false
                    });
                    await RecordHistoryAsync(taskId, "AddAssignee", null, null, assignee.User.Email);
                }
            }

            await context.SaveChangesAsync();
        }

        public async Task RemoveAssigneeAsync(int taskId, string email)
        {
            var entraUser = await context.EntraUsers.FirstOrDefaultAsync(u => u.Email == email);
            if (entraUser == null) return;

            var assignee = await context.TaskTrackerTaskAssignees.FirstOrDefaultAsync(a => a.TaskId == taskId && a.EntraUserId == entraUser.Id);
            if (assignee != null)
            {
                context.TaskTrackerTaskAssignees.Remove(assignee);
                await RecordHistoryAsync(taskId, "RemoveAssignee", null, email, null);
                await context.SaveChangesAsync();
            }
        }

        public async Task AddTagsAsync(int taskId, IEnumerable<TagViewModel> tags)
        {
            var userEmail = currentUserService.GetCurrentUser();
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            foreach (var tag in tags)
            {
                var exists = await context.TaskTrackerTaskTags.AnyAsync(tt => tt.TaskId == taskId && tt.TagId == tag.Id);
                if (!exists)
                {
                    context.TaskTrackerTaskTags.Add(new TaskTrackerTaskTag
                    {
                        TaskId = taskId,
                        TagId = tag.Id,
                        CreatedUtc = now,
                        CreatedBy = userEmail,
                        ModifiedUtc = now,
                        ModifiedBy = userEmail,
                        IsDeleted = false
                    });
                    var tagName = await context.TaskTrackerTags.Where(t => t.Id == tag.Id).Select(t => t.Name).FirstOrDefaultAsync();
                    await RecordHistoryAsync(taskId, "AddTag", null, null, tagName);
                }
            }

            await context.SaveChangesAsync();
        }

        public async Task<IEnumerable<TaskHistoryViewModel>> GetTaskHistoryAsync(int taskId)
        {
            return await context.TaskTrackerTaskHistories
                .Include(h => h.ChangedByEntraUser)
                .Where(h => h.TaskId == taskId)
                .OrderByDescending(h => h.ChangedAtUtc)
                .ThenByDescending(h => h.Id)
                .Select(h => new TaskHistoryViewModel
                {
                    Id = h.Id,
                    ChangeType = h.ChangeType,
                    Field = h.Field,
                    OldValue = h.OldValue,
                    NewValue = h.NewValue,
                    ChangedAtUtc = h.ChangedAtUtc,
                    ChangedBy = new UserInfoViewModel
                    {
                        Id = h.ChangedByEntraUser.EntraId,
                        Email = h.ChangedByEntraUser.Email,
                        DisplayName = h.ChangedByEntraUser.DisplayName,
                        PhotoUrl = $"/task-tracker/users/{h.ChangedByEntraUser.EntraId}/photo"
                    }
                })
                .ToListAsync();
        }

        public async Task<TaskListWithMetadataViewModel> GetTasksWithMetadataAsync(int projectId)
        {
            var columns = await taskListColumnService.GetColumnsAsync(projectId);
            var visibleColumns = columns
                .Where(c => c.IsVisible)
                .OrderBy(c => c.SortOrder)
                .ToList();

            var visibleCustomFieldIds = visibleColumns
                .Where(c => c.ColumnKey.StartsWith("custom:", StringComparison.OrdinalIgnoreCase))
                .Select(c => int.TryParse(c.ColumnKey.Replace("custom:", string.Empty, StringComparison.OrdinalIgnoreCase), out var id) ? id : -1)
                .Where(id => id > 0)
                .ToHashSet();

            var tasks = await context.TaskTrackerTasks
                .Include(t => t.Project)
                .Include(t => t.OwnerEntraUser)
                .Include(t => t.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.TaskTrackerTaskTags).ThenInclude(tt => tt.Tag).ThenInclude(tag => tag.OwnerEntraUser)
                .Where(t => t.ProjectId == projectId && !t.IsDeleted)
                .OrderBy(t => t.DueDate ?? DateTime.MaxValue)
                .ToListAsync();

            var viewModels = new List<TaskViewModel>();

            foreach (var task in tasks)
            {
                var viewModel = await MapToViewModelAsync(task);

                if (visibleCustomFieldIds.Count > 0 && viewModel.CustomFieldValues.Count > 0)
                {
                    viewModel.CustomFieldValues = viewModel.CustomFieldValues
                        .Where(v => visibleCustomFieldIds.Contains(v.CustomFieldDefinitionId))
                        .ToList();
                }

                viewModels.Add(viewModel);
            }

            return new TaskListWithMetadataViewModel
            {
                VisibleColumns = visibleColumns,
                Tasks = viewModels
            };
        }

        private async Task RecordHistoryAsync(int taskId, string changeType, string? field, string? oldValue, string? newValue)
        {
            var entraUserId = await GetCurrentEntraUserIdAsync();
            context.TaskTrackerTaskHistories.Add(new TaskTrackerTaskHistory
            {
                TaskId = taskId,
                ChangeType = changeType,
                Field = field,
                OldValue = oldValue,
                NewValue = newValue,
                ChangedByEntraUserId = entraUserId,
                ChangedAtUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            });
        }

        private async Task<TaskViewModel> MapToViewModelAsync(TaskTrackerTask task)
        {
            var customFieldValues = await customFieldService.GetTaskCustomFieldValuesAsync(task.Id);

            return new TaskViewModel
            {
                Id = task.Id,
                ProjectId = task.ProjectId,
                ProjectName = task.Project?.Name,
                Owner = new UserInfoViewModel
                {
                    Id = task.OwnerEntraUser.EntraId,
                    Email = task.OwnerEntraUser.Email,
                    DisplayName = task.OwnerEntraUser.DisplayName,
                    JobTitle = task.OwnerEntraUser.JobTitle,
                    Department = task.OwnerEntraUser.Department,
                    OfficeLocation = task.OwnerEntraUser.OfficeLocation,
                    PhotoUrl = $"/task-tracker/users/{task.OwnerEntraUser.EntraId}/photo"
                },
                Title = task.Title,
                Description = task.Description,
                DueDate = task.DueDate,
                Priority = task.Priority,
                Status = task.Status,
                CompletedAt = task.CompletedAt,
                CompletedBy = task.CompletedBy,
                CreatedUtc = task.CreatedUtc,
                CreatedBy = task.CreatedBy,
                CustomFieldValues = customFieldValues,
                Assignees = task.TaskTrackerTaskAssignees.Select(a => new TaskAssigneeViewModel
                {
                    Id = a.Id,
                    User = new UserInfoViewModel
                    {
                        Id = a.EntraUser.EntraId,
                        Email = a.EntraUser.Email,
                        DisplayName = a.EntraUser.DisplayName,
                        JobTitle = a.EntraUser.JobTitle,
                        Department = a.EntraUser.Department,
                        OfficeLocation = a.EntraUser.OfficeLocation,
                        PhotoUrl = $"/task-tracker/users/{a.EntraUser.EntraId}/photo"
                    },
                    CreatedUtc = a.CreatedUtc
                }).ToList(),
                Tags = task.TaskTrackerTaskTags
                    .Where(tt => !tt.Tag.IsDeleted)
                    .Select(tt => new TagViewModel
                    {
                        Id = tt.Tag.Id,
                        Name = tt.Tag.Name,
                        Color = tt.Tag.Color,
                        Owner = tt.Tag.OwnerEntraUser != null ? new UserInfoViewModel
                        {
                            Id = tt.Tag.OwnerEntraUser.EntraId,
                            Email = tt.Tag.OwnerEntraUser.Email,
                            DisplayName = tt.Tag.OwnerEntraUser.DisplayName,
                            JobTitle = tt.Tag.OwnerEntraUser.JobTitle,
                            Department = tt.Tag.OwnerEntraUser.Department,
                            OfficeLocation = tt.Tag.OwnerEntraUser.OfficeLocation,
                            PhotoUrl = $"/task-tracker/users/{tt.Tag.OwnerEntraUser.EntraId}/photo"
                        } : null,
                        ProjectId = tt.Tag.ProjectId,
                        CreatedUtc = tt.Tag.CreatedUtc,
                        CreatedBy = tt.Tag.CreatedBy
                    }).ToList()
            };
        }

        private async Task<int> GetCurrentEntraUserIdAsync()
        {
            var userId = currentUserService.GetCurrentUserId();
            var username = currentUserService.GetCurrentUser();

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
}
