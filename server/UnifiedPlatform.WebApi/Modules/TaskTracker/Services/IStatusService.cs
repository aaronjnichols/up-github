using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services;

public interface IStatusService
{
    Task<IEnumerable<StatusDefinitionViewModel>> GetProjectStatusesAsync(int projectId);
    Task<IEnumerable<StatusDefinitionViewModel>> GetPersonalStatusesAsync();
    Task<StatusDefinitionViewModel> CreateStatusAsync(CreateStatusRequest request);
    Task<StatusDefinitionViewModel?> UpdateStatusAsync(int id, UpdateStatusRequest request);
    Task<bool> DeleteStatusAsync(int id);
    Task ReorderProjectStatusesAsync(int projectId, ReorderStatusesRequest request);
    Task ReorderPersonalStatusesAsync(ReorderStatusesRequest request);
}
