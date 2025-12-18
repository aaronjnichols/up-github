namespace UnifiedPlatform.WebApi.Modules.Roles.ViewModels
{
    public class RoleSubmission
    {
        public string Name { get; set; } = string.Empty;
        public List<int> NavigationRouteIds { get; set; } = new List<int>();
    }
}
