namespace UnifiedPlatform.WebApi.NewProjects.ViewModels
{
    public class OrgCodeNode
    {
        public required FlattenedOrgCode OrgCode { get; set; }

        public List<OrgCodeNode> Children { get; set; } = new();
    }
}
