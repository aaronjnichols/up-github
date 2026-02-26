using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.Modules.NewProjects.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.NewProjects.Services
{
    /// <summary>
    /// Defines methods for retrieving organizational codes and project summary information from Vision.
    /// </summary>
    public interface INewProjectsVisionService
    {
        /// <summary>
        /// Retrieves the organizational code, flattened for hierarchy creation
        /// </summary>
        /// <returns>The task result contains a <see cref="Result{T}"/> with a list of <see cref="FlattenedOrgCode"/> objects</returns>
        Task<Result<List<FlattenedOrgCode>>> GetFlattenedOrgCodesAsync();

        /// <summary>
        /// Builds a hierarchical tree of organization code nodes from a flat collection of organization codes.
        /// </summary>
        /// <remarks>The returned hierarchy reflects the parent-child relationships defined in the input
        /// collection. The method does not modify the input collection.</remarks>
        /// <param name="flattenedOrgCodes">A collection of flattened organization codes to be organized into a hierarchy. Each item represents a node
        /// with its parent-child relationships defined by its properties. Cannot be null.</param>
        /// <returns>A <see cref="Result{T}"/> containing a list of root-level organization code nodes, each containing its child nodes in hierarchical order. Returns
        /// an empty list if the input collection is empty.</returns>
        Result<List<OrgCodeNode>> CreateHierarchy(IEnumerable<FlattenedOrgCode> flattenedOrgCodes);

        /// <summary>
        /// Gets the list of org codes from Vision.
        /// </summary>
        Task<Result<List<OrgCode>>> GetOrgCodesAsync();

        /// <summary>
        /// Gets the list of organizations from Vision.
        /// </summary>
        Task<Result<List<Organization>>> GetOrganizationsAsync();

        /// <summary>
        /// Retrieves a list of project summaries for the specified date.
        /// </summary>
        /// <param name="date">The date for which to retrieve projects and proposals.</param>
        /// <returns>The task result contains a <see cref="Result{T}"/> with a list of project summaries for the specified date. The list is empty if no projects are found for that day.</returns>
        Task<Result<List<ProjectSummary>>> GetProjectSummariesForDayAsync(DateOnly date);

        /// <summary>
        /// Retrieves a list of project summaries within the specified date range.
        /// </summary>
        /// <param name="startDate">The start date of the range. Only project summaries with dates on or after this date are included.</param>
        /// <param name="endDate">The end date of the range. Only project summaries with dates on or before this date are included.</param>
        /// <returns>The task result contains a <see cref="Result{T}"/> with a list of project summaries for the specified date range. The list is empty if no projects are found within the range.</returns>
        Task<Result<List<ProjectSummary>>> GetProjectSummariesForDateRangeAsync(DateOnly startDate, DateOnly endDate);
    }
}
