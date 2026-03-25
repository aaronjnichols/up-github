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
        /// Asynchronously retrieves due diligence report requests created on or after the provided UTC timestamp,
        /// optionally filtered by creator.
        /// </summary>
        /// <param name="createdFromUtc">The minimum created UTC timestamp in Unix time milliseconds.</param>
        /// <param name="createdBy">Optional creator username to filter by. When null or whitespace, no creator filter is applied.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains matching requests ordered by most recent first.</returns>
        Task<List<DueDiligenceReportRequest>> GetRecentAsync(long createdFromUtc, string? createdBy = null);

        /// <summary>
        /// Asynchronously retrieves a due diligence report request by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the due diligence report request to retrieve.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the <see
        /// cref="DueDiligenceReportRequest"/> if found; otherwise, <see langword="null"/>.</returns>
        Task<DueDiligenceReportRequest?> GetByIdAsync(int id);

        /// <summary>
        /// Asynchronously retrieves a due diligence report request when the current caller can access it.
        /// Returns null when the request is missing or access is denied.
        /// </summary>
        Task<DueDiligenceReportRequest?> GetVisibleByIdAsync(int id, string username, bool isAdmin);

        /// <summary>
        /// Creates a new due diligence report request asynchronously based on the provided submission details.
        /// </summary>
        /// <param name="submission">The submission containing the information required to generate the due diligence report. Cannot be null.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the created due diligence report
        /// request.</returns>
        Task<DueDiligenceReportRequest> CreateAsync(DueDiligenceReportRequestSubmission submission);
    }
}
