using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;

using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TaskTrackerSchema;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services
{
    public class ProjectTemplateService(
        UnifiedPlatformDataContext context,
        ICurrentUserService currentUserService,
        IUserService userService,
        IEntraUserService entraUserService,
        IProjectService projectService,
        ICustomFieldService customFieldService,
        ITagService tagService,
        ITaskListColumnService taskListColumnService,
        IStatusService statusService) : IProjectTemplateService
    {
        private static readonly Dictionary<string, string> SystemColumnLabels = new(StringComparer.OrdinalIgnoreCase)
        {
            { "system:Id", "ID" },
            { "system:Title", "Title" },
            { "system:Status", "Status" },
            { "system:Priority", "Priority" },
            { "system:AssignedTo", "Assigned To" },
            { "system:DueDate", "Due Date" },
            { "system:Description", "Description" },
            { "system:CreatedBy", "Created By" },
            { "system:CreatedUtc", "Created" }
        };

        public async Task<IEnumerable<ProjectTemplateViewModel>> GetTemplatesAsync()
        {
            var userId = await GetCurrentEntraUserIdAsync();

            var templates = await context.TaskTrackerProjectTemplates
                .Include(t => t.TaskTrackerProjectTemplateMembers)
                    .ThenInclude(m => m.EntraUser)
                .Where(t => !t.IsDeleted && t.TaskTrackerProjectTemplateMembers.Any(m => m.EntraUserId == userId && !m.IsDeleted))
                .ToListAsync();

            var viewModels = new List<ProjectTemplateViewModel>();
            foreach (var template in templates)
            {
                viewModels.Add(MapToViewModel(template, userId));
            }

            return viewModels;
        }

        public async Task<ProjectTemplateViewModel?> GetTemplateByIdAsync(int id)
        {
            var userId = await GetCurrentEntraUserIdAsync();

            var template = await context.TaskTrackerProjectTemplates
                .Include(t => t.TaskTrackerProjectTemplateTasks)
                .Include(t => t.TaskTrackerProjectTemplateMembers)
                    .ThenInclude(m => m.EntraUser)
                .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted && t.TaskTrackerProjectTemplateMembers.Any(m => m.EntraUserId == userId && !m.IsDeleted));

            if (template == null) return null;

            return MapToViewModel(template, userId);
        }

        private ProjectTemplateViewModel MapToViewModel(TaskTrackerProjectTemplate template, int currentUserId)
        {
            var customFields = new List<CustomFieldDefinitionViewModel>();
            if (!string.IsNullOrEmpty(template.CustomFieldDefinitionsJson))
            {
                var dtos = JsonSerializer.Deserialize<List<TemplateCustomFieldDto>>(template.CustomFieldDefinitionsJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (dtos != null)
                {
                    customFields = dtos.Select(f => new CustomFieldDefinitionViewModel
                    {
                        Id = f.OriginalId,
                        Label = f.Label,
                        Description = f.Description,
                        FieldType = f.FieldType,
                        IsRequired = f.IsRequired,
                        DisplayOrder = f.DisplayOrder,
                        Options = f.Options.Select((o, i) => new CustomFieldOptionViewModel { Value = o, DisplayOrder = i }).ToList()
                    }).ToList();
                }
            }

            var columns = new List<TaskListColumnViewModel>();
            if (!string.IsNullOrEmpty(template.ColumnConfigJson))
            {
                var dtos = JsonSerializer.Deserialize<List<TemplateColumnConfigDto>>(template.ColumnConfigJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (dtos != null)
                {
                    columns = dtos.Select(c =>
                    {
                        var col = new TaskListColumnViewModel
                        {
                            ColumnKey = c.ColumnKey,
                            IsVisible = c.IsVisible,
                            SortOrder = c.SortOrder
                        };

                        if (c.ColumnKey.StartsWith("custom:", StringComparison.OrdinalIgnoreCase))
                        {
                            col.ColumnType = "Custom";
                            var fieldIdStr = c.ColumnKey.Replace("custom:", string.Empty, StringComparison.OrdinalIgnoreCase);
                            if (int.TryParse(fieldIdStr, out var fieldId))
                            {
                                var field = customFields.FirstOrDefault(f => f.Id == fieldId);
                                col.Label = field?.Label ?? "Custom Field";
                            }
                            else
                            {
                                col.Label = "Custom Field";
                            }
                        }
                        else
                        {
                            col.ColumnType = "System";
                            col.Label = SystemColumnLabels.GetValueOrDefault(c.ColumnKey, c.ColumnKey);
                        }

                        return col;
                    }).ToList();
                }
            }

            var statuses = new List<StatusDefinitionViewModel>();
            if (!string.IsNullOrEmpty(template.StatusDefinitionsJson))
            {
                var dtos = JsonSerializer.Deserialize<List<TemplateStatusDto>>(template.StatusDefinitionsJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (dtos != null)
                {
                    statuses = dtos.Select(s => new StatusDefinitionViewModel
                    {
                        Name = s.Name,
                        Color = s.Color,
                        SortOrder = s.SortOrder,
                        IsSystem = s.IsSystem
                    }).ToList();
                }
            }

            return new ProjectTemplateViewModel
            {
                Id = template.Id,
                Name = template.Name,
                Description = template.Description,
                CreatedUtc = template.CreatedUtc,
                CreatedBy = template.CreatedBy,
                CurrentUserRole = template.TaskTrackerProjectTemplateMembers.First(m => m.EntraUserId == currentUserId && !m.IsDeleted).Role,
                Members = template.TaskTrackerProjectTemplateMembers
                    .Where(m => !m.IsDeleted)
                    .Select(m => new ProjectTemplateMemberViewModel
                    {
                        Id = m.Id,
                        User = new UserInfoViewModel
                        {
                            Id = m.EntraUser.EntraId,
                            Email = m.EntraUser.Email,
                            DisplayName = m.EntraUser.DisplayName,
                            PhotoUrl = m.EntraUser.PhotoBlobUri
                        },
                        Role = m.Role,
                        CreatedUtc = m.CreatedUtc
                    }).ToList(),
                Tasks = (template.TaskTrackerProjectTemplateTasks ?? new List<TaskTrackerProjectTemplateTask>())
                    .Where(task => !task.IsDeleted)
                    .Select(task => new ProjectTemplateTaskViewModel
                    {
                        Id = task.Id,
                        Title = task.Title,
                        Description = task.Description,
                        Priority = task.Priority,
                        Status = task.Status,
                        RelativeDueDateDays = task.RelativeDueDateDays,
                        Tags = !string.IsNullOrEmpty(task.TagsJson)
                            ? JsonSerializer.Deserialize<List<string>>(task.TagsJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new()
                            : new(),
                        CustomFieldValues = !string.IsNullOrEmpty(task.CustomFieldValuesJson)
                            ? JsonSerializer.Deserialize<List<TaskCustomFieldValueViewModel>>(task.CustomFieldValuesJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new()
                            : new()
                    }).ToList(),
                CustomFields = customFields,
                Columns = columns,
                Statuses = statuses
            };
        }

        public async Task<ProjectTemplateViewModel?> UpdateTemplateAsync(int id, UpdateTemplateRequest request)
        {
            var userId = await GetCurrentEntraUserIdAsync();
            var template = await context.TaskTrackerProjectTemplates
                .Include(t => t.TaskTrackerProjectTemplateMembers)
                .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);

            if (template == null) return null;

            // Check if user is admin
            if (!template.TaskTrackerProjectTemplateMembers.Any(m => m.EntraUserId == userId && m.Role == "Admin" && !m.IsDeleted))
                return null;

            template.Name = request.Name;
            template.Description = request.Description;

            if (request.CustomFields != null)
            {
                template.CustomFieldDefinitionsJson = JsonSerializer.Serialize(request.CustomFields.Select(f => new TemplateCustomFieldDto
                {
                    OriginalId = f.Id,
                    Label = f.Label,
                    Description = f.Description,
                    FieldType = f.FieldType,
                    IsRequired = f.IsRequired,
                    DisplayOrder = f.DisplayOrder,
                    Options = f.Options.Select(o => o.Value).ToList()
                }));
            }

            if (request.Columns != null)
            {
                template.ColumnConfigJson = JsonSerializer.Serialize(request.Columns.Select(c => new TemplateColumnConfigDto
                {
                    ColumnKey = c.ColumnKey,
                    IsVisible = c.IsVisible,
                    SortOrder = c.SortOrder
                }));
            }

            if (request.Statuses != null)
            {
                template.StatusDefinitionsJson = JsonSerializer.Serialize(request.Statuses.Select(s => new TemplateStatusDto
                {
                    Name = s.Name,
                    Color = s.Color,
                    SortOrder = s.SortOrder,
                    IsSystem = s.IsSystem
                }));
            }

            template.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            template.ModifiedBy = currentUserService.GetCurrentUser();

            await context.SaveChangesAsync();
            return await GetTemplateByIdAsync(id);
        }

        public async Task<ProjectTemplateViewModel> CreateTemplateFromProjectAsync(int projectId, string templateName, string? description, List<int>? taskIds = null)
        {
            var userEmail = currentUserService.GetCurrentUser();
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            // 1. Fetch project data
            var project = await context.TaskTrackerProjects.FirstOrDefaultAsync(p => p.Id == projectId && !p.IsDeleted);
            if (project == null) throw new ArgumentException("Project not found");

            var customFields = await customFieldService.GetProjectCustomFieldsAsync(projectId);
            var tags = await tagService.GetProjectTagsAsync(projectId);
            var columnConfigs = await taskListColumnService.GetColumnsAsync(projectId);
            var statuses = await statusService.GetProjectStatusesAsync(projectId);
            var tasks = await projectService.GetProjectTasksAsync(projectId);

            // 2. Prepare JSON blobs
            var customFieldJson = JsonSerializer.Serialize(customFields.Select(f => new
            {
                f.Label,
                f.Description,
                f.FieldType,
                f.IsRequired,
                f.DisplayOrder,
                Options = f.Options.Select(o => o.Value).ToList(),
                OriginalId = f.Id // Store to map task list columns
            }));

            var tagsJson = JsonSerializer.Serialize(tags.Select(t => new
            {
                t.Name,
                t.Color
            }));

            var columnConfigJson = JsonSerializer.Serialize(columnConfigs.Select(c => new
            {
                c.ColumnKey,
                c.IsVisible,
                c.SortOrder
            }));

            var statusDefinitionsJson = JsonSerializer.Serialize(statuses.Select(s => new
            {
                s.Name,
                s.Color,
                s.SortOrder,
                s.IsSystem
            }));

            // 3. Create Template
            var template = new TaskTrackerProjectTemplate
            {
                Name = templateName,
                Description = description,
                CustomFieldDefinitionsJson = customFieldJson,
                StatusDefinitionsJson = statusDefinitionsJson,
                TagsJson = tagsJson,
                ColumnConfigJson = columnConfigJson,
                CreatedUtc = now,
                CreatedBy = userEmail,
                ModifiedUtc = now,
                ModifiedBy = userEmail,
                IsDeleted = false
            };

            context.TaskTrackerProjectTemplates.Add(template);

            // Add Creator as Admin
            var userId = await GetCurrentEntraUserIdAsync();
            context.TaskTrackerProjectTemplateMembers.Add(new TaskTrackerProjectTemplateMember
            {
                Template = template,
                EntraUserId = userId,
                Role = "Admin",
                CreatedUtc = now,
                CreatedBy = userEmail,
                ModifiedUtc = now,
                ModifiedBy = userEmail,
                IsDeleted = false
            });

            await context.SaveChangesAsync();

            // 4. Create Template Tasks
            var filteredTasks = taskIds != null
                ? tasks.Where(t => taskIds.Contains(t.Id))
                : tasks.Where(t => t.Status != "Completed");

            foreach (var task in filteredTasks)
            {
                context.TaskTrackerProjectTemplateTasks.Add(new TaskTrackerProjectTemplateTask
                {
                    TemplateId = template.Id,
                    Title = task.Title,
                    Description = task.Description,
                    Priority = task.Priority,
                    Status = task.Status,
                    RelativeDueDateDays = task.DueDate.HasValue
                        ? (int)(task.DueDate.Value.Date - DateTime.UtcNow.Date).TotalDays
                        : null,
                    TagsJson = JsonSerializer.Serialize(task.Tags.Select(t => t.Name).ToList()),
                    CustomFieldValuesJson = JsonSerializer.Serialize(task.CustomFieldValues.Select(v => new
                    {
                        v.CustomFieldDefinitionId,
                        v.TextValue,
                        v.NumberValue,
                        v.DateValue,
                        v.BooleanValue,
                        v.OptionValue
                    }).ToList()),
                    CreatedUtc = now,
                    CreatedBy = userEmail,
                    ModifiedUtc = now,
                    ModifiedBy = userEmail,
                    IsDeleted = false
                });
            }

            await context.SaveChangesAsync();

            return (await GetTemplateByIdAsync(template.Id))!;
        }

        public async Task<ProjectViewModel> CreateProjectFromTemplateAsync(int templateId, string newProjectName, string? newProjectDescription)
        {
            var userId = await GetCurrentEntraUserIdAsync();

            var template = await context.TaskTrackerProjectTemplates
                .Include(t => t.TaskTrackerProjectTemplateTasks)
                .FirstOrDefaultAsync(t => t.Id == templateId && !t.IsDeleted && t.TaskTrackerProjectTemplateMembers.Any(m => m.EntraUserId == userId && !m.IsDeleted));

            if (template == null) throw new ArgumentException("Template not found");

            // 1. Create the project using ProjectService
            var projectModel = new ProjectViewModel
            {
                Name = newProjectName,
                Description = newProjectDescription ?? template.Description
            };

            var createdProject = await projectService.CreateProjectAsync(projectModel);
            var projectId = createdProject.Id;

            // 2. Recreate Custom Fields
            var idMapping = new Dictionary<int, int>();
            if (!string.IsNullOrEmpty(template.CustomFieldDefinitionsJson))
            {
                var fields = JsonSerializer.Deserialize<List<TemplateCustomFieldDto>>(template.CustomFieldDefinitionsJson);
                if (fields != null)
                {
                    foreach (var field in fields.OrderBy(f => f.DisplayOrder))
                    {
                        var createdField = await customFieldService.CreateCustomFieldAsync(new CreateCustomFieldDefinitionRequest
                        {
                            ProjectId = projectId,
                            Label = field.Label,
                            Description = field.Description,
                            FieldType = field.FieldType,
                            IsRequired = field.IsRequired,
                            DisplayOrder = field.DisplayOrder,
                            Options = field.Options
                        });
                        idMapping[field.OriginalId] = createdField.Id;
                    }
                }
            }

            // 3. Recreate Statuses
            if (!string.IsNullOrEmpty(template.StatusDefinitionsJson))
            {
                var statuses = JsonSerializer.Deserialize<List<TemplateStatusDto>>(template.StatusDefinitionsJson);
                if (statuses != null)
                {
                    // Fetch existing (default) statuses to update/remove
                    var existingStatuses = await context.TaskTrackerStatusDefinitions
                        .Where(s => s.ProjectId == projectId && !s.IsDeleted)
                        .ToListAsync();

                    foreach (var status in statuses)
                    {
                        var existing = existingStatuses.FirstOrDefault(s => s.Name == status.Name);
                        if (existing != null)
                        {
                            existing.Color = status.Color;
                            existing.SortOrder = status.SortOrder;
                            existing.IsSystem = status.IsSystem;
                        }
                        else
                        {
                            context.TaskTrackerStatusDefinitions.Add(new TaskTrackerStatusDefinition
                            {
                                ProjectId = projectId,
                                Name = status.Name,
                                Color = status.Color,
                                SortOrder = status.SortOrder,
                                IsSystem = status.IsSystem,
                                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                                CreatedBy = currentUserService.GetCurrentUser(),
                                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                                ModifiedBy = currentUserService.GetCurrentUser(),
                                IsDeleted = false
                            });
                        }
                    }

                    // Remove existing statuses that are not in the template
                    foreach (var existing in existingStatuses)
                    {
                        if (!statuses.Any(s => s.Name == existing.Name))
                        {
                            existing.IsDeleted = true;
                        }
                    }
                    await context.SaveChangesAsync();
                }
            }

            // 4. Recreate Tags
            if (!string.IsNullOrEmpty(template.TagsJson))
            {
                var tags = JsonSerializer.Deserialize<List<TemplateTagDto>>(template.TagsJson);
                if (tags != null)
                {
                    foreach (var tag in tags)
                    {
                        await tagService.CreateTagAsync(new TagViewModel
                        {
                            Name = tag.Name,
                            Color = tag.Color,
                            ProjectId = projectId
                        });
                    }
                }
            }

            // 4. Recreate Column Configs with ID mapping
            if (!string.IsNullOrEmpty(template.ColumnConfigJson))
            {
                var configs = JsonSerializer.Deserialize<List<TemplateColumnConfigDto>>(template.ColumnConfigJson);
                if (configs != null)
                {
                    var newConfigs = new List<TaskListColumnViewModel>();
                    foreach (var config in configs)
                    {
                        var columnKey = config.ColumnKey;
                        if (columnKey.StartsWith("custom:"))
                        {
                            var oldId = int.Parse(columnKey.Replace("custom:", ""));
                            if (idMapping.TryGetValue(oldId, out var newId))
                            {
                                columnKey = $"custom:{newId}";
                            }
                            else
                            {
                                continue; // Skip if field wasn't recreated
                            }
                        }

                        newConfigs.Add(new TaskListColumnViewModel
                        {
                            ColumnKey = columnKey,
                            IsVisible = config.IsVisible,
                            SortOrder = config.SortOrder
                        });
                    }
                    await taskListColumnService.SaveColumnsAsync(projectId, newConfigs);
                }
            }

            // 5. Build Mappings for Task Assignments
            var newProjectTags = await tagService.GetProjectTagsAsync(projectId);
            var tagMap = newProjectTags.ToDictionary(t => t.Name, t => t.Id);

            var newProjectFields = await customFieldService.GetProjectCustomFieldsAsync(projectId);
            var fieldOptionMap = newProjectFields.ToDictionary(
                f => f.Id,
                f => f.Options.ToDictionary(o => o.Value, o => o.Id)
            );

            var userEmail = currentUserService.GetCurrentUser();
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var createdTaskAuditEntries = new List<(TaskTrackerTask Task, List<string> TagNames, List<(string Label, string Value)> CustomFieldValues)>();

            // 6. Create Template Tasks
            foreach (var templateTask in template.TaskTrackerProjectTemplateTasks.Where(t => !t.IsDeleted))
            {
                var dueDate = templateTask.RelativeDueDateDays.HasValue
                    ? DateTime.UtcNow.AddDays(templateTask.RelativeDueDateDays.Value)
                    : (DateTime?)null;

                var newTask = new TaskTrackerTask
                {
                    ProjectId = projectId,
                    OwnerEntraUserId = userId,
                    Title = templateTask.Title,
                    Description = templateTask.Description,
                    Priority = templateTask.Priority,
                    Status = templateTask.Status,
                    DueDate = dueDate,
                    CreatedUtc = now,
                    CreatedBy = userEmail,
                    ModifiedUtc = now,
                    ModifiedBy = userEmail,
                    IsDeleted = false
                };
                var tagNames = new List<string>();
                var customFieldValues = new List<(string Label, string Value)>();

                // Restore Task Tags
                if (!string.IsNullOrEmpty(templateTask.TagsJson))
                {
                    var taskTagNames = JsonSerializer.Deserialize<List<string>>(templateTask.TagsJson);
                    if (taskTagNames != null)
                    {
                        foreach (var tagName in taskTagNames)
                        {
                            if (tagMap.TryGetValue(tagName, out var tagId))
                            {
                                tagNames.Add(tagName);
                                newTask.TaskTrackerTaskTags.Add(new TaskTrackerTaskTag
                                {
                                    TagId = tagId,
                                    CreatedUtc = now,
                                    CreatedBy = userEmail,
                                    ModifiedUtc = now,
                                    ModifiedBy = userEmail,
                                    IsDeleted = false
                                });
                            }
                        }
                    }
                }

                // Restore Task Custom Field Values
                if (!string.IsNullOrEmpty(templateTask.CustomFieldValuesJson))
                {
                    var taskFieldValues = JsonSerializer.Deserialize<List<TaskCustomFieldValueViewModel>>(templateTask.CustomFieldValuesJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (taskFieldValues != null)
                    {
                        foreach (var val in taskFieldValues)
                        {
                            if (idMapping.TryGetValue(val.CustomFieldDefinitionId, out var newFieldId))
                            {
                                var field = newProjectFields.FirstOrDefault(f => f.Id == newFieldId);
                                var newValue = new TaskTrackerTaskCustomFieldValue
                                {
                                    CustomFieldDefinitionId = newFieldId,
                                    TextValue = val.TextValue,
                                    NumberValue = val.NumberValue,
                                    DateValue = NormalizeDateValue(val.DateValue),
                                    BooleanValue = val.BooleanValue,
                                    EntraUserId = await ResolveEmployeeEntraUserIdAsync(val.EmployeeValue),
                                    CreatedUtc = now,
                                    CreatedBy = userEmail,
                                    ModifiedUtc = now,
                                    ModifiedBy = userEmail
                                };

                                if (val.OptionValue != null && fieldOptionMap.TryGetValue(newFieldId, out var options))
                                {
                                    if (options.TryGetValue(val.OptionValue, out var newOptionId))
                                    {
                                        newValue.OptionId = newOptionId;
                                    }
                                }
                                newTask.TaskTrackerTaskCustomFieldValues.Add(newValue);
                                var displayValue = field == null ? null : GetCustomFieldDisplayValue(field, val);
                                if (field != null && !string.IsNullOrWhiteSpace(displayValue))
                                {
                                    customFieldValues.Add((field.Label, displayValue));
                                }
                            }
                        }
                    }
                }

                await context.TaskTrackerTasks.AddAsync(newTask);
                createdTaskAuditEntries.Add((newTask, tagNames, customFieldValues));
            }

            await context.SaveChangesAsync();
            foreach (var createdTask in createdTaskAuditEntries)
            {
                TaskTrackerHistory.AddEntry(
                    context,
                    createdTask.Task.Id,
                    userId,
                    TaskTrackerHistory.ChangeTypes.Created,
                    TaskTrackerHistory.Fields.Source,
                    null,
                    TaskTrackerHistory.CreateSourceValue(TaskTrackerHistory.Sources.TemplateApply, template.Name),
                    now);

                foreach (var tagName in createdTask.TagNames)
                {
                    TaskTrackerHistory.AddEntry(
                        context,
                        createdTask.Task.Id,
                        userId,
                        TaskTrackerHistory.ChangeTypes.AddTag,
                        null,
                        null,
                        tagName,
                        now);
                }

                foreach (var customFieldValue in createdTask.CustomFieldValues)
                {
                    TaskTrackerHistory.AddEntry(
                        context,
                        createdTask.Task.Id,
                        userId,
                        TaskTrackerHistory.ChangeTypes.SetCustomField,
                        customFieldValue.Label,
                        null,
                        customFieldValue.Value,
                        now);
                }
            }
            await context.SaveChangesAsync();

            return await projectService.GetProjectByIdAsync(projectId) ?? createdProject;
        }

        public async Task<bool> DeleteTemplateAsync(int id)
        {
            var userId = await GetCurrentEntraUserIdAsync();

            var template = await context.TaskTrackerProjectTemplates
                .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted &&
                    t.TaskTrackerProjectTemplateMembers.Any(m => m.EntraUserId == userId && m.Role == "Admin" && !m.IsDeleted));

            if (template == null) return false;

            template.IsDeleted = true;
            template.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            template.ModifiedBy = currentUserService.GetCurrentUser();

            await context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> AddMemberAsync(int templateId, ProjectTemplateMemberViewModel member)
        {
            var currentUserId = await GetCurrentEntraUserIdAsync();
            var template = await context.TaskTrackerProjectTemplates
                .Include(t => t.TaskTrackerProjectTemplateMembers)
                .FirstOrDefaultAsync(t => t.Id == templateId && !t.IsDeleted);

            if (template == null) return false;

            if (!template.TaskTrackerProjectTemplateMembers.Any(m => m.EntraUserId == currentUserId && m.Role == "Admin" && !m.IsDeleted))
                return false;

            var entraUser = await entraUserService.GetOrCreateUserAsync(member.User.Id, member.User.Email, member.User.DisplayName);

            if (template.TaskTrackerProjectTemplateMembers.Any(m => m.EntraUserId == entraUser.Id && !m.IsDeleted))
                return true;

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUserEmail = currentUserService.GetCurrentUser();

            context.TaskTrackerProjectTemplateMembers.Add(new TaskTrackerProjectTemplateMember
            {
                TemplateId = templateId,
                EntraUserId = entraUser.Id,
                Role = member.Role,
                CreatedUtc = now,
                CreatedBy = currentUserEmail,
                ModifiedUtc = now,
                ModifiedBy = currentUserEmail,
                IsDeleted = false
            });

            await context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateMemberRoleAsync(int templateId, string email, string role)
        {
            var currentUserId = await GetCurrentEntraUserIdAsync();
            var template = await context.TaskTrackerProjectTemplates
                .Include(t => t.TaskTrackerProjectTemplateMembers)
                .FirstOrDefaultAsync(t => t.Id == templateId && !t.IsDeleted &&
                    t.TaskTrackerProjectTemplateMembers.Any(m => m.EntraUserId == currentUserId && m.Role == "Admin" && !m.IsDeleted));

            if (template == null) return false;

            var member = await context.TaskTrackerProjectTemplateMembers
                .Include(m => m.EntraUser)
                .FirstOrDefaultAsync(m => m.TemplateId == templateId && (m.EntraUser.Email == email || m.EntraUser.UserPrincipalName == email) && !m.IsDeleted);

            if (member == null) return false;

            member.Role = role;
            member.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            member.ModifiedBy = currentUserService.GetCurrentUser();

            await context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RemoveMemberAsync(int templateId, string email)
        {
            var currentUserId = await GetCurrentEntraUserIdAsync();
            var template = await context.TaskTrackerProjectTemplates
                .Include(t => t.TaskTrackerProjectTemplateMembers)
                .FirstOrDefaultAsync(t => t.Id == templateId && !t.IsDeleted &&
                    t.TaskTrackerProjectTemplateMembers.Any(m => m.EntraUserId == currentUserId && m.Role == "Admin" && !m.IsDeleted));

            if (template == null) return false;

            var member = await context.TaskTrackerProjectTemplateMembers
                .Include(m => m.EntraUser)
                .FirstOrDefaultAsync(m => m.TemplateId == templateId && (m.EntraUser.Email == email || m.EntraUser.UserPrincipalName == email) && !m.IsDeleted);

            if (member == null) return false;

            member.IsDeleted = true;
            member.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            member.ModifiedBy = currentUserService.GetCurrentUser();

            await context.SaveChangesAsync();
            return true;
        }

        private static string? GetCustomFieldDisplayValue(CustomFieldDefinitionViewModel field, TaskCustomFieldValueViewModel value)
        {
            return field.FieldType switch
            {
                "Boolean" => value.BooleanValue.HasValue ? (value.BooleanValue.Value ? "True" : "False") : null,
                "Date" => NormalizeDateValue(value.DateValue) is DateOnly dateValue ? FormatDateValue(dateValue) : null,
                "Employee" => value.EmployeeValue?.DisplayName ?? value.EmployeeValue?.Email,
                "Dropdown" => value.OptionValue,
                "Number" => value.NumberValue?.ToString(),
                "Text" => value.TextValue,
                _ => null
            };
        }

        private async Task<int?> ResolveEmployeeEntraUserIdAsync(UserInfoViewModel? employeeValue)
        {
            var normalizedEmployee = NormalizeEmployeeValue(employeeValue);
            if (normalizedEmployee == null)
            {
                return null;
            }

            var employee = await entraUserService.GetOrCreateUserAsync(
                normalizedEmployee.Id,
                normalizedEmployee.Email,
                normalizedEmployee.DisplayName);

            return employee.Id;
        }

        private static UserInfoViewModel? NormalizeEmployeeValue(UserInfoViewModel? value)
        {
            if (value == null
                || string.IsNullOrWhiteSpace(value.Id)
                || string.IsNullOrWhiteSpace(value.Email))
            {
                return null;
            }

            var email = value.Email.Trim();
            return new UserInfoViewModel
            {
                Id = value.Id.Trim(),
                Email = email,
                DisplayName = string.IsNullOrWhiteSpace(value.DisplayName) ? email : value.DisplayName.Trim(),
                JobTitle = string.IsNullOrWhiteSpace(value.JobTitle) ? null : value.JobTitle.Trim(),
                Department = string.IsNullOrWhiteSpace(value.Department) ? null : value.Department.Trim(),
                OfficeLocation = string.IsNullOrWhiteSpace(value.OfficeLocation) ? null : value.OfficeLocation.Trim(),
                PhotoUrl = value.PhotoUrl
            };
        }

        private static DateOnly? NormalizeDateValue(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var trimmed = value.Trim();
            if (DateOnly.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateOnly))
            {
                return dateOnly;
            }

            if (DateTimeOffset.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dateTimeOffset))
            {
                return DateOnly.FromDateTime(dateTimeOffset.Date);
            }

            if (DateTime.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dateTime))
            {
                return DateOnly.FromDateTime(dateTime.Date);
            }

            throw new ArgumentException($"Date value '{value}' is not valid.");
        }

        private static string FormatDateValue(DateOnly value)
        {
            return value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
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

        private class TemplateCustomFieldDto
        {
            public int OriginalId { get; set; }
            public string Label { get; set; } = null!;
            public string? Description { get; set; }
            public string FieldType { get; set; } = null!;
            public bool IsRequired { get; set; }
            public int DisplayOrder { get; set; }
            public List<string> Options { get; set; } = new();
        }

        private class TemplateTagDto
        {
            public string Name { get; set; } = null!;
            public string Color { get; set; } = null!;
        }

        private class TemplateColumnConfigDto
        {
            public string ColumnKey { get; set; } = null!;
            public bool IsVisible { get; set; }
            public int SortOrder { get; set; }
        }

        private class TemplateStatusDto
        {
            public string Name { get; set; } = null!;
            public string Color { get; set; } = null!;
            public int SortOrder { get; set; }
            public bool IsSystem { get; set; }
        }
    }
}
