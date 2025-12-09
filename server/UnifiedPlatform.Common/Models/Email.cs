namespace UnifiedPlatform.Common.Models
{
    public class Email
    {
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public List<string> Recipients { get; set; } = new List<string>();
    }
}
