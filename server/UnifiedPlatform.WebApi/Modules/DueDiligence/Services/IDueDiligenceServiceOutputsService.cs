using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence.Services
{
    public interface IDueDiligenceServiceOutputsService
    {
        Task<List<DueDiligenceServiceOutput>> GetOutputsByServiceIdAsync(int serviceId);
        Task<DueDiligenceServiceOutput?> CreateOutputAsync(int serviceId, DueDiligenceServiceOutputSubmission submission);

        Task<List<DueDiligenceServiceOutputOption>> GetOutputOptionsByServiceIdAsync(int serviceId);
        Task<DueDiligenceServiceOutputOption?> CreateOutputOptionAsync(int serviceId, DueDiligenceServiceOutputOptionSubmission submission);
    }
}
