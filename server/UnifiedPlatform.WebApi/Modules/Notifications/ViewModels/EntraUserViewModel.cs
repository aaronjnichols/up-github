namespace UnifiedPlatform.WebApi.Modules.Notifications.ViewModels
{
    public class EntraUserViewModel
    {
        public int Id { get; set; }
        public string EntraId { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string DisplayName { get; set; } = null!;
        public string? PhotoUrl { get; set; }
        public string? PhotoBlobUri { get; set; }
        public string? UserPrincipalName { get; set; }
        public string? JobTitle { get; set; }
        public string? Department { get; set; }
        public string? OfficeLocation { get; set; }
        public long LastSyncedUtc { get; set; }
        public long CreatedUtc { get; set; }
        public long ModifiedUtc { get; set; }
    }
}
