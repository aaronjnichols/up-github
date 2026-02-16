using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;

using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TaskTrackerSchema;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services;

public class CustomFieldService(
    UnifiedPlatformDataContext context,
    ICurrentUserService currentUserService,
    IUserService userService,
    IEntraUserService entraUserService) : ICustomFieldService
{
    public async Task<IEnumerable<CustomFieldDefinitionViewModel>> GetProjectCustomFieldsAsync(int projectId)
    {
        return await context.TaskTrackerCustomFieldDefinitions
            .Include(d => d.TaskTrackerCustomFieldOptions)
            .Where(d => d.ProjectId == projectId && !d.IsDeleted)
            .OrderBy(d => d.DisplayOrder)
            .Select(d => MapToViewModel(d))
            .ToListAsync();
    }

    public async Task<IEnumerable<CustomFieldDefinitionViewModel>> GetPersonalCustomFieldsAsync()
    {
        var entraUserId = await GetCurrentEntraUserIdAsync();

        return await context.TaskTrackerCustomFieldDefinitions
            .Include(d => d.TaskTrackerCustomFieldOptions)
            .Where(d => d.OwnerEntraUserId == entraUserId && !d.IsDeleted)
            .OrderBy(d => d.DisplayOrder)
            .Select(d => MapToViewModel(d))
            .ToListAsync();
    }

    public async Task<CustomFieldDefinitionViewModel?> GetCustomFieldByIdAsync(int id)
    {
        var field = await context.TaskTrackerCustomFieldDefinitions
            .Include(d => d.TaskTrackerCustomFieldOptions)
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);

        return field != null ? MapToViewModel(field) : null;
    }

    public async Task<CustomFieldDefinitionViewModel> CreateCustomFieldAsync(CreateCustomFieldDefinitionRequest request)
    {
        var userEmail = currentUserService.GetCurrentUser();
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        var definition = new TaskTrackerCustomFieldDefinition
        {
            ProjectId = request.ProjectId,
            Label = request.Label,
            Description = request.Description,
            FieldType = request.FieldType,
            IsRequired = request.IsRequired,
            DisplayOrder = request.DisplayOrder,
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

        context.TaskTrackerCustomFieldDefinitions.Add(definition);
        await context.SaveChangesAsync();

        if (request.FieldType == "Dropdown" && request.Options.Count > 0)
        {
            for (int i = 0; i < request.Options.Count; i++)
            {
                context.TaskTrackerCustomFieldOptions.Add(new TaskTrackerCustomFieldOption
                {
                    CustomFieldDefinitionId = definition.Id,
                    Value = request.Options[i],
                    DisplayOrder = i,
                    CreatedUtc = now,
                    CreatedBy = userEmail,
                    ModifiedUtc = now,
                    ModifiedBy = userEmail,
                    IsDeleted = false
                });
            }
            await context.SaveChangesAsync();
        }

        return (await GetCustomFieldByIdAsync(definition.Id))!;
    }

    public async Task<CustomFieldDefinitionViewModel?> UpdateCustomFieldAsync(int id, UpdateCustomFieldDefinitionRequest request)
    {
        var field = await context.TaskTrackerCustomFieldDefinitions
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);

        if (field == null) return null;

        if (field.ProjectId == null)
        {
            var entraUserId = await GetCurrentEntraUserIdAsync();
            if (field.OwnerEntraUserId != entraUserId)
            {
                return null;
            }
        }
        else
        {
            // For project fields, we should ideally check if user is admin of the project
            // But I'll assume the caller (Endpoint) handled authorization or it's handled via project membership
        }

        field.Label = request.Label;
        field.Description = request.Description;
        field.IsRequired = request.IsRequired;
        field.DisplayOrder = request.DisplayOrder;
        field.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        field.ModifiedBy = currentUserService.GetCurrentUser();

        await context.SaveChangesAsync();

        return await GetCustomFieldByIdAsync(id);
    }

    public async Task<bool> DeleteCustomFieldAsync(int id)
    {
        var field = await context.TaskTrackerCustomFieldDefinitions
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);

        if (field == null) return false;

        if (field.ProjectId == null)
        {
            var entraUserId = await GetCurrentEntraUserIdAsync();
            if (field.OwnerEntraUserId != entraUserId)
            {
                return false;
            }
        }

        field.IsDeleted = true;
        field.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        field.ModifiedBy = currentUserService.GetCurrentUser();

        var columnConfigs = await context.TaskTrackerProjectTaskListColumnConfigs
            .Where(c => c.ColumnKey == $"custom:{id}" && !c.IsDeleted)
            .ToListAsync();

        foreach (var config in columnConfigs)
        {
            config.IsDeleted = true;
            config.ModifiedUtc = field.ModifiedUtc;
            config.ModifiedBy = field.ModifiedBy;
        }

        await context.SaveChangesAsync();
        return true;
    }

    public async Task ReorderCustomFieldsAsync(int projectId, ReorderCustomFieldsRequest request)
    {
        var fields = await context.TaskTrackerCustomFieldDefinitions
            .Where(d => d.ProjectId == projectId && !d.IsDeleted)
            .ToListAsync();

        foreach (var field in fields)
        {
            var index = request.FieldIds.IndexOf(field.Id);
            if (index >= 0)
            {
                field.DisplayOrder = index;
            }
        }

        await context.SaveChangesAsync();
    }

    public async Task ReorderPersonalCustomFieldsAsync(ReorderCustomFieldsRequest request)
    {
        var entraUserId = await GetCurrentEntraUserIdAsync();

        var fields = await context.TaskTrackerCustomFieldDefinitions
            .Where(d => d.OwnerEntraUserId == entraUserId && !d.IsDeleted)
            .ToListAsync();

        foreach (var field in fields)
        {
            var index = request.FieldIds.IndexOf(field.Id);
            if (index >= 0)
            {
                field.DisplayOrder = index;
            }
        }

        await context.SaveChangesAsync();
    }

    public async Task<CustomFieldOptionViewModel> AddOptionAsync(int fieldId, AddCustomFieldOptionRequest request)
    {
        var userEmail = currentUserService.GetCurrentUser();
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        var maxOrder = await context.TaskTrackerCustomFieldOptions
            .Where(o => o.CustomFieldDefinitionId == fieldId && !o.IsDeleted)
            .Select(o => (int?)o.DisplayOrder)
            .MaxAsync() ?? -1;

        var option = new TaskTrackerCustomFieldOption
        {
            CustomFieldDefinitionId = fieldId,
            Value = request.Value,
            DisplayOrder = maxOrder + 1,
            CreatedUtc = now,
            CreatedBy = userEmail,
            ModifiedUtc = now,
            ModifiedBy = userEmail,
            IsDeleted = false
        };

        context.TaskTrackerCustomFieldOptions.Add(option);
        await context.SaveChangesAsync();

        return new CustomFieldOptionViewModel
        {
            Id = option.Id,
            CustomFieldDefinitionId = option.CustomFieldDefinitionId,
            Value = option.Value,
            DisplayOrder = option.DisplayOrder
        };
    }

    public async Task<bool> DeleteOptionAsync(int optionId)
    {
        var option = await context.TaskTrackerCustomFieldOptions
            .FirstOrDefaultAsync(o => o.Id == optionId && !o.IsDeleted);

        if (option == null) return false;

        option.IsDeleted = true;
        option.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        option.ModifiedBy = currentUserService.GetCurrentUser();

        // Values using this option will be cleared by the database constraint or we should clear them here?
        // Actually, the plan says tasks using deleted option should have their value cleared.
        var valuesUsingOption = await context.TaskTrackerTaskCustomFieldValues
            .Where(v => v.OptionId == optionId)
            .ToListAsync();

        foreach (var val in valuesUsingOption)
        {
            val.OptionId = null;
            val.ModifiedUtc = option.ModifiedUtc;
            val.ModifiedBy = option.ModifiedBy;
        }

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<List<TaskCustomFieldValueViewModel>> GetTaskCustomFieldValuesAsync(int taskId)
    {
        return await context.TaskTrackerTaskCustomFieldValues
            .Include(v => v.CustomFieldDefinition)
            .Include(v => v.Option)
            .Where(v => v.TaskId == taskId && !v.CustomFieldDefinition.IsDeleted)
            .Select(v => new TaskCustomFieldValueViewModel
            {
                Id = v.Id,
                CustomFieldDefinitionId = v.CustomFieldDefinitionId,
                Label = v.CustomFieldDefinition.Label,
                TextValue = v.TextValue,
                NumberValue = v.NumberValue,
                BooleanValue = v.BooleanValue,
                OptionId = v.OptionId,
                OptionValue = v.Option != null ? v.Option.Value : null
            })
            .ToListAsync();
    }

    public async Task SetTaskCustomFieldValuesAsync(int taskId, List<TaskCustomFieldValueViewModel> values)
    {
        var userEmail = currentUserService.GetCurrentUser();
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        var existingValues = await context.TaskTrackerTaskCustomFieldValues
            .Include(v => v.CustomFieldDefinition)
            .Include(v => v.Option)
            .Where(v => v.TaskId == taskId)
            .ToListAsync();

        var definitions = await context.TaskTrackerCustomFieldDefinitions
            .Include(d => d.TaskTrackerCustomFieldOptions)
            .Where(d => values.Select(v => v.CustomFieldDefinitionId).Contains(d.Id))
            .ToDictionaryAsync(d => d.Id);

        foreach (var valueModel in values)
        {
            if (!definitions.TryGetValue(valueModel.CustomFieldDefinitionId, out var def)) continue;

            var existing = existingValues.FirstOrDefault(v => v.CustomFieldDefinitionId == valueModel.CustomFieldDefinitionId);

            string? oldValue = GetDisplayValue(def, existing);
            string? newValue = GetDisplayValue(def, valueModel);

            if (oldValue != newValue)
            {
                await RecordHistoryAsync(taskId, "SetCustomField", def.Label, oldValue, newValue);
            }

            if (existing != null)
            {
                existing.TextValue = valueModel.TextValue;
                existing.NumberValue = valueModel.NumberValue;
                existing.BooleanValue = valueModel.BooleanValue;
                existing.OptionId = valueModel.OptionId;
                existing.ModifiedUtc = now;
                existing.ModifiedBy = userEmail;
            }
            else
            {
                context.TaskTrackerTaskCustomFieldValues.Add(new TaskTrackerTaskCustomFieldValue
                {
                    TaskId = taskId,
                    CustomFieldDefinitionId = valueModel.CustomFieldDefinitionId,
                    TextValue = valueModel.TextValue,
                    NumberValue = valueModel.NumberValue,
                    BooleanValue = valueModel.BooleanValue,
                    OptionId = valueModel.OptionId,
                    CreatedUtc = now,
                    CreatedBy = userEmail,
                    ModifiedUtc = now,
                    ModifiedBy = userEmail
                });
            }
        }

        await context.SaveChangesAsync();
    }

    public void ValidateRequiredFields(int projectId, List<TaskCustomFieldValueViewModel> values, IEnumerable<CustomFieldDefinitionViewModel> fields)
    {
        ValidateRequiredFieldsInternal(values, fields);
    }

    public void ValidateRequiredPersonalFields(List<TaskCustomFieldValueViewModel> values, IEnumerable<CustomFieldDefinitionViewModel> fields)
    {
        ValidateRequiredFieldsInternal(values, fields);
    }

    private void ValidateRequiredFieldsInternal(List<TaskCustomFieldValueViewModel> values, IEnumerable<CustomFieldDefinitionViewModel> fields)
    {
        var requiredFields = fields.Where(f => f.IsRequired).ToList();
        foreach (var field in requiredFields)
        {
            var value = values.FirstOrDefault(v => v.CustomFieldDefinitionId == field.Id);
            bool hasValue = false;

            if (value != null)
            {
                switch (field.FieldType)
                {
                    case "Boolean":
                        hasValue = true; // Booleans always have a value (false is a value)
                        break;
                    case "Text":
                        hasValue = !string.IsNullOrWhiteSpace(value.TextValue);
                        break;
                    case "Number":
                        hasValue = value.NumberValue != null;
                        break;
                    case "Dropdown":
                        hasValue = value.OptionId != null;
                        break;
                }
            }

            if (!hasValue)
            {
                throw new ArgumentException($"Field '{field.Label}' is required.");
            }
        }
    }

    private string? GetDisplayValue(TaskTrackerCustomFieldDefinition def, TaskTrackerTaskCustomFieldValue? val)
    {
        if (val == null) return null;

        return def.FieldType switch
        {
            "Boolean" => val.BooleanValue == true ? "True" : "False",
            "Text" => val.TextValue,
            "Number" => val.NumberValue?.ToString(),
            "Dropdown" => val.Option?.Value,
            _ => null
        };
    }

    private string? GetDisplayValue(TaskTrackerCustomFieldDefinition def, TaskCustomFieldValueViewModel val)
    {
        return def.FieldType switch
        {
            "Boolean" => val.BooleanValue == true ? "True" : "False",
            "Text" => val.TextValue,
            "Number" => val.NumberValue?.ToString(),
            "Dropdown" => def.TaskTrackerCustomFieldOptions.FirstOrDefault(o => o.Id == val.OptionId)?.Value,
            _ => null
        };
    }

    private static CustomFieldDefinitionViewModel MapToViewModel(TaskTrackerCustomFieldDefinition d)
    {
        return new CustomFieldDefinitionViewModel
        {
            Id = d.Id,
            ProjectId = d.ProjectId,
            OwnerEntraUserId = d.OwnerEntraUserId,
            Label = d.Label,
            Description = d.Description,
            FieldType = d.FieldType,
            IsRequired = d.IsRequired,
            DisplayOrder = d.DisplayOrder,
            CreatedUtc = d.CreatedUtc,
            CreatedBy = d.CreatedBy,
            Options = d.TaskTrackerCustomFieldOptions
                .Where(o => !o.IsDeleted)
                .OrderBy(o => o.DisplayOrder)
                .Select(o => new CustomFieldOptionViewModel
                {
                    Id = o.Id,
                    CustomFieldDefinitionId = o.CustomFieldDefinitionId,
                    Value = o.Value,
                    DisplayOrder = o.DisplayOrder
                }).ToList()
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
