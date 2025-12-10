namespace UnifiedPlatform.WebApi.Modules.NewProjects.ViewModels
{
    public class OrgCodeNode
    {
        public required FlattenedOrgCode OrgCode { get; set; }

        public List<OrgCodeNode> Children { get; set; } = new();
    }
}
