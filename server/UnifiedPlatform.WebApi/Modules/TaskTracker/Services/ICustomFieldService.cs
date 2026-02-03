using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services;

public interface ICustomFieldService
{
    Task<IEnumerable<CustomFieldDefinitionViewModel>> GetProjectCustomFieldsAsync(int projectId);
    Task<IEnumerable<CustomFieldDefinitionViewModel>> GetPersonalCustomFieldsAsync();
    Task<CustomFieldDefinitionViewModel?> GetCustomFieldByIdAsync(int id);
    Task<CustomFieldDefinitionViewModel> CreateCustomFieldAsync(CreateCustomFieldDefinitionRequest request);
    Task<CustomFieldDefinitionViewModel?> UpdateCustomFieldAsync(int id, UpdateCustomFieldDefinitionRequest request);
    Task<bool> DeleteCustomFieldAsync(int id);
    Task ReorderCustomFieldsAsync(int projectId, ReorderCustomFieldsRequest request);
    Task ReorderPersonalCustomFieldsAsync(ReorderCustomFieldsRequest request);
    Task<CustomFieldOptionViewModel> AddOptionAsync(int fieldId, AddCustomFieldOptionRequest request);
    Task<bool> DeleteOptionAsync(int optionId);
    Task<List<TaskCustomFieldValueViewModel>> GetTaskCustomFieldValuesAsync(int taskId);
    Task SetTaskCustomFieldValuesAsync(int taskId, List<TaskCustomFieldValueViewModel> values);
    void ValidateRequiredFields(int projectId, List<TaskCustomFieldValueViewModel> values, IEnumerable<CustomFieldDefinitionViewModel> fields);
    void ValidateRequiredPersonalFields(List<TaskCustomFieldValueViewModel> values, IEnumerable<CustomFieldDefinitionViewModel> fields);
}
