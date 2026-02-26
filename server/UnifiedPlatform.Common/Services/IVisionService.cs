using UnifiedPlatform.Common.Results;

namespace UnifiedPlatform.Common.Services
{
    public interface IVisionService
    {
        Task<Result<List<VisionEmployeeHierarchyEntry>>> GetHierarchyForEmployeeNumber(string employeeNumber);
        Task<Result<VisionUser>> GetVisionUserFromUsername(string username);
        Task<Result<List<VisionUser>>> GetVisionUsersByEmployeeNumbers(IEnumerable<string> employeeNumbers);
    }
}
