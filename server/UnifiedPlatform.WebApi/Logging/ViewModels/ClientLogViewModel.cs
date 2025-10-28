
namespace UnifiedPlatform.WebApi.Logging.ViewModels
{
    public class ClientLogViewModel
    {
        public required string Level { get; set; }
        public required string Message { get; set; }
        public object? Data { get; set; }
    }
}
