namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels
{
    public class DueDiligenceChatRequest
    {
        public required string LatestUserMessage { get; set; }
        public DueDiligenceChatTurn[] RecentConversation { get; set; } = [];
    }

    public class DueDiligenceChatResponse
    {
        public required string LatestUserMessage { get; set; }
        public DueDiligenceChatTurn[] RecentConversation { get; set; } = [];
        public required string Answer { get; set; }
        public string[] UsedSections { get; set; } = [];
    }

    public class DueDiligenceChatTurn
    {
        public required string Role { get; set; }
        public required string Message { get; set; }
    }
}
