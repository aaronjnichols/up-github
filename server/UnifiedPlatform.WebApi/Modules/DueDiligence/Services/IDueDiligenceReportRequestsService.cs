using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence.Services
{
    public interface IDueDiligenceReportRequestsService
    {
        /// <summary>
        /// Asynchronously retrieves all due diligence report requests.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation. The task result contains a list of all <see
        /// cref="DueDiligenceReportRequest"/> objects. If no requests exist, the list will be empty.</returns>
        Task<List<DueDiligenceReportRequest>> GetAllAsync();

        /// <summary>
        /// Asynchronously retrieves a due diligence report request by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the due diligence report request to retrieve.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the <see
        /// cref="DueDiligenceReportRequest"/> if found; otherwise, <see langword="null"/>.</returns>
        Task<DueDiligenceReportRequest?> GetByIdAsync(int id);

        /// <summary>
        /// Creates a new due diligence report request asynchronously based on the provided submission details.
        /// </summary>
        /// <param name="submission">The submission containing the information required to generate the due diligence report. Cannot be null.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the created due diligence report
        /// request.</returns>
        Task<DueDiligenceReportRequest> CreateAsync(DueDiligenceReportRequestSubmission submission);
    }
}
