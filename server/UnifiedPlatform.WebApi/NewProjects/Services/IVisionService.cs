using UnifiedPlatform.WebApi.ProjectsByDay.ViewModels;

namespace UnifiedPlatform.WebApi.ProjectsByDay.Services
{
    public interface IVisionService
    {
        Task<List<ProjectSummary>> GetProjectSummariesForDayAsync(DateOnly date);
        Task<List<ProjectSummary>> GetProjectSummariesForDateRangeAsync(DateOnly startDate, DateOnly endDate);
    }
}
