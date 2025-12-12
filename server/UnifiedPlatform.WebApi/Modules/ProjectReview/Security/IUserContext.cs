using UnifiedPlatform.WebApi.ProjectReview.ViewModels;

namespace UnifiedPlatform.WebApi.ProjectReview.Security
{
    public interface IUserContext
    {
        Task<bool> SetCurrentEmployee(string employeeNumber);
        Task<List<Employee>> GetProjectManagers();
    }
}
