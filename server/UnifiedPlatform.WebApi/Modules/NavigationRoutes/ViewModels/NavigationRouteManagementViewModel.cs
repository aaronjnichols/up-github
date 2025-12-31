namespace UnifiedPlatform.WebApi.Modules.NavigationRoutes.ViewModels
{
    public class NavigationRouteManagementViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string RouteCode { get; set; } = string.Empty;
        public string IconCode { get; set; } = string.Empty;
        public string ExternalURI { get; set; } = string.Empty;
        public string SecurityGroups { get; set; } = string.Empty;
        public string? EntraGroupIds { get; set; }
        public string? ModuleCode { get; set; }
        public bool OpenInNewTab { get; set; }
        public bool IsEnabled { get; set; }
        public bool IsBeta { get; set; }
    }
}
