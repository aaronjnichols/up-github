using UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Security
{
    public interface IUserContext
    {
        Task<bool> SetCurrentEmployee(string employeeNumber);
        Task<List<Employee>> GetProjectManagers();
    }
}
