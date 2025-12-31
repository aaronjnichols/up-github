namespace UnifiedPlatform.WebApi.Modules.CurrentUser.ViewModels
{
    public class NavigationRouteViewModel
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public required string Description { get; set; }
        public required string RouteCode { get; set; }
        public required string IconCode { get; set; }
        public required string ExternalURI { get; set; }
        public required string SecurityGroups { get; set; }
        public string? EntraGroupIds { get; set; }
        public string? ModuleCode { get; set; }
        public required bool OpenInNewTab { get; set; }
        public required bool IsEnabled { get; set; }
        public required bool IsBeta { get; set; }
    }
}
