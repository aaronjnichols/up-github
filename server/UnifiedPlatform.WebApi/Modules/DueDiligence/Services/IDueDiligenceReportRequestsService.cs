using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence.Services
{
    public interface IDueDiligenceReportRequestsService
    {
        Task<List<DueDiligenceReportRequest>> GetAllAsync();
        Task<DueDiligenceReportRequest?> GetByIdAsync(int id);
        Task<DueDiligenceReportRequest> CreateAsync(DueDiligenceReportRequestSubmission submission);
    }
}
