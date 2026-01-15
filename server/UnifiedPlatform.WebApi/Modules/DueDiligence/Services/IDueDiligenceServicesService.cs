using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence.Services
{
    public interface IDueDiligenceServicesService
    {
        Task<List<DueDiligenceService>> GetAllServicesAsync();
        Task<DueDiligenceService?> GetServiceByIdAsync(int id);
        Task<DueDiligenceService?> CreateServiceAsync(DueDiligenceServiceSubmission submission);
        Task<DueDiligenceServiceOption?> CreateServiceOptionAsync(int serviceId, DueDiligenceServiceOptionSubmission submission);
    }
}
