namespace UnifiedPlatform.Common.Models.NewProjects
{
    public class OrgCodeNode
    {
        public required FlattenedOrgCode OrgCode { get; set; }

        public List<OrgCodeNode> Children { get; set; } = new();
    }
}
