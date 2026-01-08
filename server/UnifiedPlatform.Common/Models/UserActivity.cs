namespace UnifiedPlatform.Common.Models
{
    public class UserActivity
    {
        public string Username { get; set; } = string.Empty;
        public string Route { get; set; } = string.Empty;
        public string HttpMethod { get; set; } = string.Empty;
        public string? Feature { get; set; }
        public string? Endpoint { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public long DurationMilliseconds { get; set; }
        public int? StatusCode { get; set; }
        public string? ErrorMessage { get; set; }
        public Dictionary<string, string>? CustomProperties { get; set; }
    }
}
