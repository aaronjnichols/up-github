using System.Text.Json;

namespace UnifiedPlatform.Common.Models.NewProjects
{
    /// <summary>
    /// Filter configuration for New Projects email subscriptions.
    /// </summary>
    public class NewProjectsFilterConfig
    {
        public string ChargeType { get; set; } = "R";
        public string[]? ProfitCenters { get; set; }
        public Dictionary<int, OrgLevelCodeSelection[]>? OrgLevels { get; set; }
        public Dictionary<string, JsonElement>? AgGridFilterModel { get; set; }
    }

    /// <summary>
    /// Represents a selected org code at a specific level.
    /// </summary>
    public class OrgLevelCodeSelection
    {
        public string Code { get; set; } = "";
        public string Label { get; set; } = "";
    }
}
