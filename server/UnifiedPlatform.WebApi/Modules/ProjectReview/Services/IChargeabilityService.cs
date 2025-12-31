using UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels;
using static UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels.ChargeabilityDailySummaries;
using static UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels.ChargeabilityWeekSummaries;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Services
{
    public interface IChargeabilityService
    {
        Task<List<ChargeabilityResult>> GetChargeabilityResultsAsync(string projectManagerEmployeeNumber,
                                                                            string currentEmployeeNumber,
                                                                            List<Employee> employees);

        Task<List<ChargeabilityWeekSummaryGrouped>?> GetChargeabilityWeekSummaryGroupedAsync(List<Employee> employees, Employee currentEmployee);
        Task<List<ChargeabilityDailySummaryResult>> GetWeeklyChargeabilityReport(string projectManager,
                                                                                 DateTime monday,
                                                                                 List<Employee> employees,
                                                                                 bool exportToExcel = false);
    }
}
