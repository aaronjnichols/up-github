
namespace UnifiedPlatform.WebApi.Logging.ViewModels
{
    public class ClientLogViewModel
    {
        public required string Level { get; set; }
        public required string Message { get; set; }
        public object? Data { get; set; }
        public required string Username { get; set; }
        public required string Source { get; set; }
        public DateTime? Timestamp { get; set; }
    }
}
