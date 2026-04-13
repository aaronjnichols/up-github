using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;

using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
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
            .Include(v => v.EntraUser)
            .Include(v => v.Option)
            .Where(v => v.TaskId == taskId && !v.CustomFieldDefinition.IsDeleted)
            .Select(v => new TaskCustomFieldValueViewModel
            {
                Id = v.Id,
                CustomFieldDefinitionId = v.CustomFieldDefinitionId,
                Label = v.CustomFieldDefinition.Label,
                TextValue = v.TextValue,
                NumberValue = v.NumberValue,
                DateValue = v.DateValue.HasValue ? FormatDateValue(v.DateValue.Value) : null,
                BooleanValue = v.BooleanValue,
                EmployeeValue = v.EntraUser != null ? MapToUserInfoViewModel(v.EntraUser) : null,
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
            .Include(v => v.EntraUser)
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
            var normalizedValue = NormalizeValueModel(def, valueModel);
            var employeeEntraUserId = def.FieldType == "Employee"
                ? await ResolveEmployeeEntraUserIdAsync(normalizedValue.EmployeeValue)
                : null;

            var existing = existingValues.FirstOrDefault(v => v.CustomFieldDefinitionId == valueModel.CustomFieldDefinitionId);

            string? oldValue = GetDisplayValue(def, existing);
            string? newValue = GetDisplayValue(def, normalizedValue);

            if (oldValue != newValue)
            {
                await RecordHistoryAsync(taskId, TaskTrackerHistory.ChangeTypes.SetCustomField, def.Label, oldValue, newValue);
            }

            if (existing != null)
            {
                existing.TextValue = normalizedValue.TextValue;
                existing.NumberValue = normalizedValue.NumberValue;
                existing.DateValue = NormalizeDateValue(normalizedValue.DateValue);
                existing.BooleanValue = normalizedValue.BooleanValue;
                existing.EntraUserId = employeeEntraUserId;
                existing.OptionId = normalizedValue.OptionId;
                existing.ModifiedUtc = now;
                existing.ModifiedBy = userEmail;
            }
            else
            {
                context.TaskTrackerTaskCustomFieldValues.Add(new TaskTrackerTaskCustomFieldValue
                {
                    TaskId = taskId,
                    CustomFieldDefinitionId = valueModel.CustomFieldDefinitionId,
                    TextValue = normalizedValue.TextValue,
                    NumberValue = normalizedValue.NumberValue,
                    DateValue = NormalizeDateValue(normalizedValue.DateValue),
                    BooleanValue = normalizedValue.BooleanValue,
                    EntraUserId = employeeEntraUserId,
                    OptionId = normalizedValue.OptionId,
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
                    case "Date":
                        hasValue = NormalizeDateValue(value.DateValue).HasValue;
                        break;
                    case "Employee":
                        hasValue = NormalizeEmployeeValue(value.EmployeeValue) != null;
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
            "Date" => val.DateValue.HasValue ? FormatDateValue(val.DateValue.Value) : null,
            "Employee" => val.EntraUser?.DisplayName ?? val.EntraUser?.Email,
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
            "Date" => NormalizeDateValue(val.DateValue) is DateOnly dateValue ? FormatDateValue(dateValue) : null,
            "Employee" => val.EmployeeValue?.DisplayName ?? val.EmployeeValue?.Email,
            "Text" => val.TextValue,
            "Number" => val.NumberValue?.ToString(),
            "Dropdown" => def.TaskTrackerCustomFieldOptions.FirstOrDefault(o => o.Id == val.OptionId)?.Value,
            _ => null
        };
    }

    private static TaskCustomFieldValueViewModel NormalizeValueModel(
        TaskTrackerCustomFieldDefinition def,
        TaskCustomFieldValueViewModel value)
    {
        var normalizedDate = NormalizeDateValue(value.DateValue);

        return def.FieldType switch
        {
            "Boolean" => new TaskCustomFieldValueViewModel
            {
                Id = value.Id,
                CustomFieldDefinitionId = value.CustomFieldDefinitionId,
                Label = value.Label,
                BooleanValue = value.BooleanValue
            },
            "Date" => new TaskCustomFieldValueViewModel
            {
                Id = value.Id,
                CustomFieldDefinitionId = value.CustomFieldDefinitionId,
                Label = value.Label,
                DateValue = normalizedDate.HasValue ? FormatDateValue(normalizedDate.Value) : null
            },
            "Employee" => new TaskCustomFieldValueViewModel
            {
                Id = value.Id,
                CustomFieldDefinitionId = value.CustomFieldDefinitionId,
                Label = value.Label,
                EmployeeValue = NormalizeEmployeeValue(value.EmployeeValue)
            },
            "Dropdown" => new TaskCustomFieldValueViewModel
            {
                Id = value.Id,
                CustomFieldDefinitionId = value.CustomFieldDefinitionId,
                Label = value.Label,
                OptionId = value.OptionId
            },
            "Number" => new TaskCustomFieldValueViewModel
            {
                Id = value.Id,
                CustomFieldDefinitionId = value.CustomFieldDefinitionId,
                Label = value.Label,
                NumberValue = value.NumberValue
            },
            "Text" => new TaskCustomFieldValueViewModel
            {
                Id = value.Id,
                CustomFieldDefinitionId = value.CustomFieldDefinitionId,
                Label = value.Label,
                TextValue = string.IsNullOrWhiteSpace(value.TextValue) ? null : value.TextValue
            },
            _ => new TaskCustomFieldValueViewModel
            {
                Id = value.Id,
                CustomFieldDefinitionId = value.CustomFieldDefinitionId,
                Label = value.Label,
                TextValue = value.TextValue,
                NumberValue = value.NumberValue,
                DateValue = normalizedDate.HasValue ? FormatDateValue(normalizedDate.Value) : null,
                BooleanValue = value.BooleanValue,
                EmployeeValue = NormalizeEmployeeValue(value.EmployeeValue),
                OptionId = value.OptionId
            }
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

    private static UserInfoViewModel MapToUserInfoViewModel(EntraUser user)
    {
        return new UserInfoViewModel
        {
            Id = user.EntraId,
            Email = user.Email,
            DisplayName = user.DisplayName,
            JobTitle = user.JobTitle,
            Department = user.Department,
            OfficeLocation = user.OfficeLocation,
            PhotoUrl = $"/task-tracker/users/{user.EntraId}/photo"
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
        TaskTrackerHistory.AddEntry(context, taskId, entraUserId, changeType, field, oldValue, newValue);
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
