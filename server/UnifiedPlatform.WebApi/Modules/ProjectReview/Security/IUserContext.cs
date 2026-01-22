using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Security
{
    public interface IUserContext
    {
        Task<Result<bool>> SetCurrentEmployee(string employeeNumber);
        Task<Result<List<Employee>>> GetProjectManagers();
    }
}
