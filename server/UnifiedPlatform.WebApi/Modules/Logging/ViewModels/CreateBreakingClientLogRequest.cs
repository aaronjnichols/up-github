using System.Text.Json;
using System.Text.Json.Serialization;

namespace UnifiedPlatform.WebApi.Modules.Logging.ViewModels
{
    public class CreateBreakingClientLogRequest
    {
        public string? Level { get; set; }
        public string? Message { get; set; }
        public BreakingClientLogDataRequest? Data { get; set; }
    }

    public class BreakingClientLogDataRequest
    {
        public List<BreakingClientBreadcrumbRequest>? Breadcrumbs { get; set; }
        public string? Category { get; set; }
        public string? DisplayName { get; set; }
        public string? EnvironmentName { get; set; }
        public BreakingClientErrorRequest? Error { get; set; }
        public string? ErrorCode { get; set; }
        public string? Feature { get; set; }
        public bool? IsBreaking { get; set; }
        public string? Method { get; set; }
        public string? NormalizedRoute { get; set; }
        public string? OperationName { get; set; }
        public bool? ReloadTriggered { get; set; }
        public string? RequestId { get; set; }
        public string? RequestIdSource { get; set; }
        public string? ResponseServerTiming { get; set; }
        public string? ResponseTraceparent { get; set; }
        public string? RetryAfter { get; set; }
        public string? SessionId { get; set; }
        public string? Source { get; set; }
        public int? Status { get; set; }
        public int? SuppressedDuplicateCount { get; set; }
        public long? TimestampUtc { get; set; }
        public string? TraceId { get; set; }
        public string? Url { get; set; }
        public string? UserId { get; set; }

        [JsonExtensionData]
        public Dictionary<string, JsonElement>? AdditionalData { get; set; }
    }

    public class BreakingClientErrorRequest
    {
        public string? Message { get; set; }
        public string? Name { get; set; }
        public string? Stack { get; set; }
    }

    public class BreakingClientBreadcrumbRequest
    {
        public string? ActionName { get; set; }
        public string? ActionType { get; set; }
        public string? Feature { get; set; }
        public string? OperationName { get; set; }
        public string? Route { get; set; }
        public long? TimestampUtc { get; set; }
        public string? TraceId { get; set; }
    }
}
