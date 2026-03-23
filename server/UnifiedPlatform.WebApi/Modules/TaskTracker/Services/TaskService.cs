using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Models;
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
        IVisionService visionService,
        ICustomFieldService customFieldService,
        ITaskListColumnService taskListColumnService) : ITaskService
    {
        private static readonly HashSet<string> DefaultStatusNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "To Do",
            "In Progress",
            "Completed"
        };

        public async Task<IEnumerable<TaskViewModel>> GetMyTasksAsync()
        {
            var entraUserId = await GetCurrentEntraUserIdAsync();

            var tasks = await context.TaskTrackerTasks
                .Include(t => t.Project)
                .Include(t => t.OwnerEntraUser)
                .Include(t => t.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.TaskTrackerTaskTags).ThenInclude(tt => tt.Tag).ThenInclude(tag => tag.OwnerEntraUser)
                .Include(t => t.InverseParentTask.Where(st => !st.IsDeleted)).ThenInclude(st => st.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.ParentTask)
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

        public async Task<TeamTasksWithMetadataViewModel> GetMyTeamTasksAsync()
        {
            var columns = await taskListColumnService.GetTeamColumnsAsync();
            var visibleColumns = columns
                .Where(c => c.IsVisible)
                .OrderBy(c => c.SortOrder)
                .ToList();

            var currentUsername = currentUserService.GetCurrentUser();
            if (string.IsNullOrWhiteSpace(currentUsername))
            {
                throw new InvalidOperationException("Unable to determine current user.");
            }

            var visionUser = await visionService.GetVisionUserFromUsername(currentUsername);
            if (visionUser.IsFailure)
            {
                throw new InvalidOperationException("Unable to find Vision user.");
            }

            var hierarchy = await visionService.GetHierarchyForEmployeeNumber(visionUser.Value.EmployeeNumber);
            if (hierarchy.IsFailure)
            {
                throw new InvalidOperationException("Unable to load hierarchy.");
            }

            var reportEntries = hierarchy.Value
                .Where(x => x.EmployeeNumber != visionUser.Value.EmployeeNumber)
                .ToList();

            if (reportEntries.Count == 0)
            {
                return new TeamTasksWithMetadataViewModel
                {
                    VisibleColumns = visibleColumns,
                    Tasks = [],
                    TeamMembers = []
                };
            }

            var visionUsers = await visionService.GetVisionUsersByEmployeeNumbers(reportEntries.Select(x => x.EmployeeNumber));
            if (visionUsers.IsFailure)
            {
                throw new InvalidOperationException("Unable to resolve hierarchy users.");
            }

            var visionUserMap = visionUsers.Value
                .Where(x => !string.IsNullOrWhiteSpace(x.EmployeeNumber) && !string.IsNullOrWhiteSpace(x.Username))
                .GroupBy(x => x.EmployeeNumber, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(x => x.Key, x => x.Select(y => y.Username).First(), StringComparer.OrdinalIgnoreCase);

            var teamMembers = new List<TeamMemberViewModel>();
            foreach (var reportEntry in reportEntries)
            {
                if (!visionUserMap.TryGetValue(reportEntry.EmployeeNumber, out var username))
                {
                    continue;
                }

                var userDetails = await ResolveUserDetailsAsync(username);
                if (string.IsNullOrWhiteSpace(userDetails?.Email))
                {
                    continue;
                }

                var photoEntraUser = await context.EntraUsers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => !x.IsDeleted && (x.Email.ToLower() == userDetails.Email.ToLower() || (x.UserPrincipalName != null && x.UserPrincipalName.ToLower() == userDetails.Email.ToLower())));

                teamMembers.Add(new TeamMemberViewModel
                {
                    Id = reportEntry.EmployeeNumber,
                    Name = userDetails.DisplayName,
                    Email = userDetails.Email,
                    PhotoUrl = photoEntraUser == null ? null : $"/task-tracker/users/{photoEntraUser.EntraId}/photo"
                });
            }

            if (teamMembers.Count == 0)
            {
                return new TeamTasksWithMetadataViewModel
                {
                    VisibleColumns = visibleColumns,
                    Tasks = [],
                    TeamMembers = []
                };
            }

            var teamEmails = teamMembers
                .Select(x => x.Email.ToLower())
                .Distinct(StringComparer.OrdinalIgnoreCase)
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
                .Include(t => t.InverseParentTask.Where(st => !st.IsDeleted)).ThenInclude(st => st.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.ParentTask)
                .Where(t => !t.IsDeleted && t.ProjectId != null && t.TaskTrackerTaskAssignees.Any(a => teamEmails.Contains(a.EntraUser.Email.ToLower()) || (a.EntraUser.UserPrincipalName != null && teamEmails.Contains(a.EntraUser.UserPrincipalName.ToLower()))))
                .OrderBy(t => t.DueDate ?? DateTime.MaxValue)
                .ToListAsync();

            var parentTaskIds = tasks
                .Where(t => t.ParentTaskId.HasValue)
                .Select(t => t.ParentTaskId!.Value)
                .Distinct()
                .ToList();
            var missingParentTaskIds = parentTaskIds
                .Where(parentTaskId => tasks.All(t => t.Id != parentTaskId))
                .ToList();
            if (missingParentTaskIds.Count > 0)
            {
                var parentTasks = await context.TaskTrackerTasks
                    .Include(t => t.Project)
                    .Include(t => t.OwnerEntraUser)
                    .Include(t => t.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                    .Include(t => t.TaskTrackerTaskTags).ThenInclude(tt => tt.Tag).ThenInclude(tag => tag.OwnerEntraUser)
                    .Include(t => t.InverseParentTask.Where(st => !st.IsDeleted)).ThenInclude(st => st.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                    .Include(t => t.ParentTask)
                    .Where(t => !t.IsDeleted && missingParentTaskIds.Contains(t.Id))
                    .ToListAsync();

                tasks.AddRange(parentTasks);
            }

            tasks = tasks
                .OrderBy(t => t.DueDate ?? DateTime.MaxValue)
                .ThenBy(t => t.Id)
                .ToList();

            var mappedTasks = new List<TaskViewModel>();
            foreach (var task in tasks)
            {
                var mapped = await MapToViewModelAsync(task);
                if (visibleCustomFieldIds.Count > 0 && mapped.CustomFieldValues.Count > 0)
                {
                    mapped.CustomFieldValues = mapped.CustomFieldValues
                        .Where(v => visibleCustomFieldIds.Contains(v.CustomFieldDefinitionId))
                        .ToList();
                }
                mappedTasks.Add(mapped);
            }

            return new TeamTasksWithMetadataViewModel
            {
                VisibleColumns = visibleColumns,
                Tasks = mappedTasks,
                TeamMembers = teamMembers
                    .GroupBy(x => x.Email, StringComparer.OrdinalIgnoreCase)
                    .Select(x => x.First())
                    .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                    .ToList()
            };
        }

        public async Task<TaskViewModel?> GetTaskByIdAsync(int id)
        {
            var task = await context.TaskTrackerTasks
                .Include(t => t.Project)
                .Include(t => t.OwnerEntraUser)
                .Include(t => t.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.TaskTrackerTaskTags).ThenInclude(tt => tt.Tag).ThenInclude(tag => tag.OwnerEntraUser)
                .Include(t => t.InverseParentTask.Where(st => !st.IsDeleted)).ThenInclude(st => st.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.ParentTask)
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
            if (model.ProjectId.HasValue)
            {
                var currentProjectMember = await GetProjectMembershipAsync(model.ProjectId.Value, entraUser.Id);
                if (currentProjectMember == null)
                {
                    throw new UnauthorizedAccessException("You do not have access to this project.");
                }
            }
            await EnsureStatusIsValidAsync(model.ProjectId, entraUser.Id, model.Status);
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            TaskTrackerTask? parentTask = null;
            var shouldInheritParentAssignees = false;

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

            if (model.ParentTaskId.HasValue)
            {
                parentTask = await context.TaskTrackerTasks
                    .FirstOrDefaultAsync(t => t.Id == model.ParentTaskId && !t.IsDeleted);
                if (parentTask == null)
                    throw new ArgumentException("Parent task not found.");

                if (parentTask.ParentTaskId.HasValue)
                    throw new ArgumentException("Sub-tasks cannot have their own sub-tasks.");

                if (parentTask.ProjectId != model.ProjectId)
                    throw new ArgumentException("Sub-task must belong to the same project as its parent.");

                if (parentTask.ProjectId.HasValue)
                {
                    var project = await context.TaskTrackerProjects
                        .FirstOrDefaultAsync(p => p.Id == parentTask.ProjectId && !p.IsDeleted);
                    if (project == null || !project.SubTasksEnabled)
                        throw new ArgumentException("Sub-tasks are not enabled for this project.");
                    shouldInheritParentAssignees = !project.SubTaskAssigneesEnabled;
                }
                else
                {
                    var userSetting = await context.TaskTrackerUserSettings
                        .FirstOrDefaultAsync(s => s.EntraUserId == entraUser.Id);
                    if (userSetting == null || !userSetting.SubTasksEnabled)
                        throw new ArgumentException("Sub-tasks are not enabled for personal tasks.");
                }

                task.ParentTaskId = model.ParentTaskId;
            }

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

            if (shouldInheritParentAssignees && parentTask != null)
            {
                await SyncTaskAssigneesFromParentAsync(task.Id, parentTask.Id, userEmail, false);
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
                .Include(t => t.InverseParentTask.Where(st => !st.IsDeleted)).ThenInclude(st => st.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.ParentTask)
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
            TaskTrackerProjectMember? currentMember = null;

            if (task.ProjectId.HasValue)
            {
                currentMember = await GetProjectMembershipAsync(task.ProjectId.Value, entraUserId);
                if (currentMember == null)
                {
                    throw new UnauthorizedAccessException("You do not have access to this project task.");
                }
            }
            else if (task.OwnerEntraUserId != entraUserId)
            {
                throw new UnauthorizedAccessException("You do not have access to this task.");
            }

            if (task.ProjectId != model.ProjectId && task.ProjectId != null)
            {
                if (currentMember != null && currentMember.Role == "User")
                {
                    throw new UnauthorizedAccessException("Only project admins can reassign tasks to different projects.");
                }
            }
            if (task.ProjectId != model.ProjectId && model.ProjectId.HasValue)
            {
                var targetProjectMember = await GetProjectMembershipAsync(model.ProjectId.Value, entraUserId);
                if (targetProjectMember == null)
                {
                    throw new UnauthorizedAccessException("You must be a member of the target project.");
                }
            }
            await EnsureStatusIsValidAsync(model.ProjectId, task.OwnerEntraUserId, model.Status);

            // Record property changes before updating the task object
            if (task.Title != model.Title) await RecordHistoryAsync(id, "SetProperty", "Title", task.Title, model.Title);
            if (task.Description != model.Description) await RecordHistoryAsync(id, "SetProperty", "Description", task.Description, model.Description);
            if (task.DueDate?.Date != model.DueDate?.Date) await RecordHistoryAsync(id, "SetProperty", "DueDate", task.DueDate?.ToString("yyyy-MM-dd"), model.DueDate?.ToString("yyyy-MM-dd"));
            if (task.Priority != model.Priority) await RecordHistoryAsync(id, "SetProperty", "Priority", task.Priority, model.Priority);

            if (task.Status != model.Status)
            {
                if (task.Status != "Completed" && model.Status == "Completed")
                {
                    await EnsureTaskCanBeCompletedAsync(id);
                }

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

            if (model.ParentTaskId.HasValue && task.ParentTaskId != model.ParentTaskId)
            {
                var hasSubTasks = await context.TaskTrackerTasks
                    .AnyAsync(t => t.ParentTaskId == id && !t.IsDeleted);
                if (hasSubTasks)
                    throw new ArgumentException("A task with sub-tasks cannot become a sub-task.");

                var parentTask = await context.TaskTrackerTasks
                    .FirstOrDefaultAsync(t => t.Id == model.ParentTaskId && !t.IsDeleted);
                if (parentTask == null)
                    throw new ArgumentException("Parent task not found.");
                if (parentTask.ParentTaskId.HasValue)
                    throw new ArgumentException("Cannot nest sub-tasks more than one level.");
                if (parentTask.ProjectId != model.ProjectId)
                    throw new ArgumentException("Sub-task must belong to the same project as its parent.");
            }

            task.ProjectId = model.ProjectId;
            task.ParentTaskId = model.ParentTaskId;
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

            if (model.ParentTaskId.HasValue && await ShouldSubTasksInheritParentAssigneesAsync(model.ProjectId))
            {
                model.Assignees = await GetTaskAssigneesAsViewModelsAsync(model.ParentTaskId.Value);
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

            if (!task.ParentTaskId.HasValue && await ShouldSubTasksInheritParentAssigneesAsync(task.ProjectId))
            {
                await SyncSubTaskAssigneesFromParentAsync(id, userEmail, false);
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
            var entraUserId = await GetCurrentEntraUserIdAsync();
            await EnsureCanMutateTaskAsync(task, entraUserId);

            task.IsDeleted = true;
            task.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            task.ModifiedBy = currentUserService.GetCurrentUser();

            await RecordHistoryAsync(id, "Deleted", null, null, null);

            var subTasks = await context.TaskTrackerTasks
                .Where(t => t.ParentTaskId == id && !t.IsDeleted)
                .ToListAsync();

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = currentUserService.GetCurrentUser();

            foreach (var subTask in subTasks)
            {
                subTask.IsDeleted = true;
                subTask.ModifiedUtc = now;
                subTask.ModifiedBy = currentUser;
                await RecordHistoryAsync(subTask.Id, "Deleted", null, null, "Parent task deleted");
            }

            await context.SaveChangesAsync();
            return true;
        }

        public async Task<TaskViewModel?> CompleteTaskAsync(int id)
        {
            var task = await context.TaskTrackerTasks
                .Include(t => t.OwnerEntraUser)
                .Include(t => t.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.TaskTrackerTaskTags).ThenInclude(tt => tt.Tag).ThenInclude(tag => tag.OwnerEntraUser)
                .Include(t => t.InverseParentTask.Where(st => !st.IsDeleted)).ThenInclude(st => st.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.ParentTask)
                .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);
            if (task == null) return null;
            var entraUserId = await GetCurrentEntraUserIdAsync();
            await EnsureCanMutateTaskAsync(task, entraUserId);
            await EnsureTaskCanBeCompletedAsync(id);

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
                .Include(t => t.InverseParentTask.Where(st => !st.IsDeleted)).ThenInclude(st => st.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.ParentTask)
                .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);

            if (task == null)
            {
                return null;
            }
            var entraUserId = await GetCurrentEntraUserIdAsync();
            await EnsureCanMutateTaskAsync(task, entraUserId);

            var userEmail = currentUserService.GetCurrentUser();
            var firstStatus = "To Do";

            if (task.ProjectId.HasValue)
            {
                var firstStatusDef = await context.TaskTrackerStatusDefinitions
                    .Where(s => s.ProjectId == task.ProjectId && !s.IsDeleted)
                    .OrderBy(s => s.SortOrder)
                    .FirstOrDefaultAsync();

                if (firstStatusDef != null)
                {
                    firstStatus = firstStatusDef.Name;
                }
            }
            else
            {
                var firstStatusDef = await context.TaskTrackerStatusDefinitions
                    .Where(s => s.OwnerEntraUserId == task.OwnerEntraUserId && !s.IsDeleted)
                    .OrderBy(s => s.SortOrder)
                    .FirstOrDefaultAsync();

                if (firstStatusDef != null)
                {
                    firstStatus = firstStatusDef.Name;
                }
            }

            task.Status = firstStatus;
            task.Priority = "Low";
            task.CompletedAt = null;
            task.CompletedBy = null;
            task.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            task.ModifiedBy = userEmail;

            await RecordHistoryAsync(id, "Uncompleted", null, null, null);
            await RecordHistoryAsync(id, "SetProperty", "Status", "Completed", firstStatus);
            await RecordHistoryAsync(id, "SetProperty", "Priority", null, "Low");

            await context.SaveChangesAsync();

            return await MapToViewModelAsync(task);
        }

        public async Task AddAssigneesAsync(int taskId, IEnumerable<TaskAssigneeViewModel> assignees)
        {
            var task = await context.TaskTrackerTasks.FirstOrDefaultAsync(t => t.Id == taskId && !t.IsDeleted);
            if (task == null) return;
            var entraUserId = await GetCurrentEntraUserIdAsync();
            await EnsureCanMutateTaskAsync(task, entraUserId);

            var userEmail = currentUserService.GetCurrentUser();
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            // personal tasks cannot have assignees
            if (task.ProjectId == null) return;

            if (task.ParentTaskId.HasValue && await ShouldSubTasksInheritParentAssigneesAsync(task.ProjectId))
            {
                await SyncTaskAssigneesFromParentAsync(task.Id, task.ParentTaskId.Value, userEmail, false);
                await context.SaveChangesAsync();
                return;
            }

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

            if (!task.ParentTaskId.HasValue && await ShouldSubTasksInheritParentAssigneesAsync(task.ProjectId))
            {
                await SyncSubTaskAssigneesFromParentAsync(task.Id, userEmail, false);
            }

            await context.SaveChangesAsync();
        }

        public async Task RemoveAssigneeAsync(int taskId, string email)
        {
            var task = await context.TaskTrackerTasks
                .FirstOrDefaultAsync(t => t.Id == taskId && !t.IsDeleted);
            if (task == null) return;
            var entraUserId = await GetCurrentEntraUserIdAsync();
            await EnsureCanMutateTaskAsync(task, entraUserId);

            var userEmail = currentUserService.GetCurrentUser();

            if (task.ProjectId.HasValue && task.ParentTaskId.HasValue && await ShouldSubTasksInheritParentAssigneesAsync(task.ProjectId))
            {
                await SyncTaskAssigneesFromParentAsync(task.Id, task.ParentTaskId.Value, userEmail, false);
                await context.SaveChangesAsync();
                return;
            }

            var entraUser = await context.EntraUsers.FirstOrDefaultAsync(u => u.Email == email);
            if (entraUser == null) return;

            var assignee = await context.TaskTrackerTaskAssignees.FirstOrDefaultAsync(a => a.TaskId == taskId && a.EntraUserId == entraUser.Id);
            if (assignee != null)
            {
                context.TaskTrackerTaskAssignees.Remove(assignee);
                await RecordHistoryAsync(taskId, "RemoveAssignee", null, email, null);
                if (task.ProjectId.HasValue && !task.ParentTaskId.HasValue && await ShouldSubTasksInheritParentAssigneesAsync(task.ProjectId))
                {
                    await SyncSubTaskAssigneesFromParentAsync(task.Id, userEmail, false);
                }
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
                .Include(t => t.InverseParentTask.Where(st => !st.IsDeleted)).ThenInclude(st => st.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.ParentTask)
                .Where(t => t.ProjectId == projectId && !t.IsDeleted)
                .OrderBy(t => t.OrderIndex ?? int.MaxValue)
                .ThenBy(t => t.DueDate ?? DateTime.MaxValue)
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

        public async Task<TaskViewModel?> ReorderTaskAsync(int taskId, int orderIndex)
        {
            var task = await context.TaskTrackerTasks
                .Include(t => t.Project)
                .Include(t => t.OwnerEntraUser)
                .Include(t => t.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.TaskTrackerTaskTags).ThenInclude(tt => tt.Tag).ThenInclude(tag => tag.OwnerEntraUser)
                .Include(t => t.InverseParentTask.Where(st => !st.IsDeleted)).ThenInclude(st => st.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.ParentTask)
                .FirstOrDefaultAsync(t => t.Id == taskId && !t.IsDeleted);

            if (task == null)
            {
                return null;
            }
            var entraUserId = await GetCurrentEntraUserIdAsync();
            await EnsureCanMutateTaskAsync(task, entraUserId);

            var projectId = task.ProjectId;
            var oldOrderIndex = task.OrderIndex ?? int.MaxValue;

            if (projectId == null)
            {
                return null;
            }

            var allTasksInProject = await context.TaskTrackerTasks
                .Where(t => t.ProjectId == projectId && !t.IsDeleted && t.Id != taskId)
                .OrderBy(t => t.OrderIndex ?? int.MaxValue)
                .ThenBy(t => t.DueDate ?? DateTime.MaxValue)
                .ToListAsync();

            var newOrderIndex = orderIndex;
            foreach (var t in allTasksInProject)
            {
                var currentIndex = t.OrderIndex ?? int.MaxValue;
                if (oldOrderIndex < newOrderIndex)
                {
                    if (currentIndex > oldOrderIndex && currentIndex <= newOrderIndex)
                    {
                        t.OrderIndex = currentIndex - 1;
                    }
                }
                else
                {
                    if (currentIndex >= newOrderIndex && currentIndex < oldOrderIndex)
                    {
                        t.OrderIndex = currentIndex + 1;
                    }
                }
            }

            task.OrderIndex = newOrderIndex;
            task.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            task.ModifiedBy = currentUserService.GetCurrentUser() ?? "Unknown";

            await context.SaveChangesAsync();

            await RecordHistoryAsync(taskId, "Reordered", "OrderIndex", oldOrderIndex.ToString(), newOrderIndex.ToString());

            return await MapToViewModelAsync(task);
        }

        public async Task<List<TaskViewModel>> ReorderTasksAsync(List<TaskOrderItem> taskOrders)
        {
            var taskIds = taskOrders.Select(t => t.TaskId).ToList();
            var tasks = await context.TaskTrackerTasks
                .Include(t => t.Project)
                .Include(t => t.OwnerEntraUser)
                .Include(t => t.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.TaskTrackerTaskTags).ThenInclude(tt => tt.Tag).ThenInclude(tag => tag.OwnerEntraUser)
                .Include(t => t.InverseParentTask.Where(st => !st.IsDeleted)).ThenInclude(st => st.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.ParentTask)
                .Where(t => taskIds.Contains(t.Id) && !t.IsDeleted)
                .ToListAsync();
            var entraUserId = await GetCurrentEntraUserIdAsync();
            foreach (var task in tasks)
            {
                await EnsureCanMutateTaskAsync(task, entraUserId);
            }

            var taskDict = tasks.ToDictionary(t => t.Id);
            var username = currentUserService.GetCurrentUser() ?? "Unknown";
            var modifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            foreach (var order in taskOrders)
            {
                if (taskDict.TryGetValue(order.TaskId, out var task))
                {
                    task.OrderIndex = order.OrderIndex;
                    task.ModifiedUtc = modifiedUtc;
                    task.ModifiedBy = username;
                }
            }

            await context.SaveChangesAsync();

            var result = new List<TaskViewModel>();
            foreach (var task in tasks.OrderBy(t => t.OrderIndex ?? int.MaxValue))
            {
                result.Add(await MapToViewModelAsync(task));
            }

            return result;
        }

        private async Task<TaskTrackerProjectMember?> GetProjectMembershipAsync(int projectId, int entraUserId)
        {
            return await context.TaskTrackerProjectMembers
                .FirstOrDefaultAsync(m => m.ProjectId == projectId && m.EntraUserId == entraUserId && !m.IsDeleted);
        }

        private async Task EnsureTaskCanBeCompletedAsync(int taskId)
        {
            var hasIncompleteSubTasks = await context.TaskTrackerTasks.AnyAsync(t =>
                t.ParentTaskId == taskId &&
                !t.IsDeleted &&
                (t.Status != "Completed" || t.CompletedAt == null));

            if (hasIncompleteSubTasks)
            {
                throw new ArgumentException("All sub-tasks must be completed before completing the parent task.");
            }
        }

        private async Task EnsureCanMutateTaskAsync(TaskTrackerTask task, int entraUserId)
        {
            if (task.ProjectId.HasValue)
            {
                var projectMember = await GetProjectMembershipAsync(task.ProjectId.Value, entraUserId);
                if (projectMember == null)
                {
                    throw new UnauthorizedAccessException("You do not have access to this project task.");
                }
                return;
            }

            if (task.OwnerEntraUserId != entraUserId)
            {
                throw new UnauthorizedAccessException("You do not have access to this task.");
            }
        }

        private async Task EnsureStatusIsValidAsync(int? projectId, int ownerEntraUserId, string status)
        {
            if (string.IsNullOrWhiteSpace(status))
            {
                throw new ArgumentException("Status is required.");
            }

            List<string> allowedStatuses;
            if (projectId.HasValue)
            {
                allowedStatuses = await context.TaskTrackerStatusDefinitions
                    .Where(s => s.ProjectId == projectId.Value && !s.IsDeleted)
                    .Select(s => s.Name)
                    .ToListAsync();
            }
            else
            {
                allowedStatuses = await context.TaskTrackerStatusDefinitions
                    .Where(s => s.OwnerEntraUserId == ownerEntraUserId && !s.IsDeleted)
                    .Select(s => s.Name)
                    .ToListAsync();
            }

            if (allowedStatuses.Count == 0)
            {
                if (DefaultStatusNames.Contains(status))
                {
                    return;
                }

                throw new ArgumentException($"Status '{status}' is not valid for this task.");
            }

            if (!allowedStatuses.Contains(status, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"Status '{status}' is not valid for this task.");
            }
        }

        private async Task<bool> ShouldSubTasksInheritParentAssigneesAsync(int? projectId)
        {
            if (!projectId.HasValue)
            {
                return false;
            }

            var project = await context.TaskTrackerProjects
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == projectId.Value && !p.IsDeleted);

            return project != null && !project.SubTaskAssigneesEnabled;
        }

        private async Task<List<TaskAssigneeViewModel>> GetTaskAssigneesAsViewModelsAsync(int taskId)
        {
            var assignees = await context.TaskTrackerTaskAssignees
                .Include(a => a.EntraUser)
                .Where(a => a.TaskId == taskId && !a.IsDeleted)
                .ToListAsync();

            return assignees
                .Select(a => new TaskAssigneeViewModel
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
                })
                .ToList();
        }

        private async Task SyncTaskAssigneesFromParentAsync(int taskId, int parentTaskId, string userEmail, bool recordHistory)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var parentAssignees = await context.TaskTrackerTaskAssignees
                .Include(a => a.EntraUser)
                .Where(a => a.TaskId == parentTaskId && !a.IsDeleted)
                .ToListAsync();

            var parentAssigneeIds = parentAssignees
                .Select(a => a.EntraUserId)
                .ToHashSet();

            var currentAssignees = await context.TaskTrackerTaskAssignees
                .Include(a => a.EntraUser)
                .Where(a => a.TaskId == taskId && !a.IsDeleted)
                .ToListAsync();

            foreach (var currentAssignee in currentAssignees)
            {
                if (parentAssigneeIds.Contains(currentAssignee.EntraUserId))
                {
                    continue;
                }

                context.TaskTrackerTaskAssignees.Remove(currentAssignee);
                if (recordHistory)
                {
                    await RecordHistoryAsync(taskId, "RemoveAssignee", null, currentAssignee.EntraUser.Email, null);
                }
            }

            var existingAssigneeIds = currentAssignees
                .Select(a => a.EntraUserId)
                .ToHashSet();

            foreach (var parentAssignee in parentAssignees)
            {
                if (existingAssigneeIds.Contains(parentAssignee.EntraUserId))
                {
                    continue;
                }

                context.TaskTrackerTaskAssignees.Add(new TaskTrackerTaskAssignee
                {
                    TaskId = taskId,
                    EntraUserId = parentAssignee.EntraUserId,
                    CreatedUtc = now,
                    CreatedBy = userEmail,
                    ModifiedUtc = now,
                    ModifiedBy = userEmail,
                    IsDeleted = false
                });

                if (recordHistory)
                {
                    await RecordHistoryAsync(taskId, "AddAssignee", null, null, parentAssignee.EntraUser.Email);
                }
            }
        }

        private async Task SyncSubTaskAssigneesFromParentAsync(int parentTaskId, string userEmail, bool recordHistory)
        {
            var subTaskIds = await context.TaskTrackerTasks
                .Where(t => t.ParentTaskId == parentTaskId && !t.IsDeleted)
                .Select(t => t.Id)
                .ToListAsync();

            foreach (var subTaskId in subTaskIds)
            {
                await SyncTaskAssigneesFromParentAsync(subTaskId, parentTaskId, userEmail, recordHistory);
            }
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
                OrderIndex = task.OrderIndex,
                ParentTaskId = task.ParentTaskId,
                ParentTaskTitle = task.ParentTask?.Title,
                SubTasks = task.InverseParentTask
                    .Where(st => !st.IsDeleted)
                    .OrderBy(st => st.OrderIndex ?? int.MaxValue)
                    .Select(st => new SubTaskSummaryViewModel
                    {
                        Id = st.Id,
                        Title = st.Title,
                        Status = st.Status,
                        Priority = st.Priority,
                        DueDate = st.DueDate,
                        CompletedAt = st.CompletedAt,
                        OrderIndex = st.OrderIndex,
                        Assignees = st.TaskTrackerTaskAssignees.Select(a => new TaskAssigneeViewModel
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
                        }).ToList()
                    }).ToList(),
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

        private async Task<UserDetails?> ResolveUserDetailsAsync(string username)
        {
            foreach (var candidate in ExpandUsernameCandidates(username))
            {
                var details = await userService.GetUserDetailsAsync(candidate);
                if (details != null)
                {
                    return details;
                }
            }

            return null;
        }

        private static IEnumerable<string> ExpandUsernameCandidates(string username)
        {
            var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (string.IsNullOrWhiteSpace(username))
            {
                return unique;
            }

            var trimmed = username.Trim();
            unique.Add(trimmed);

            var slashIndex = trimmed.LastIndexOf('\\');
            if (slashIndex >= 0 && slashIndex < trimmed.Length - 1)
            {
                unique.Add(trimmed[(slashIndex + 1)..]);
            }

            var atIndex = trimmed.IndexOf('@');
            if (atIndex > 0)
            {
                unique.Add(trimmed[..atIndex]);
            }

            return unique;
        }
    }
}


