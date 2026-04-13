namespace UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

public class MailboxPreviewResponse
{
    public required string SampleMode { get; set; }
    public int TaskCount { get; set; }
    public List<MailboxPreviewSampleEmailViewModel> SampleEmails { get; set; } = [];
}

public class MailboxPreviewSampleEmailViewModel
{
    public string? MessageId { get; set; }
    public string? Subject { get; set; }
    public string? FromEmail { get; set; }
    public string? FromDisplayName { get; set; }
    public long? ReceivedUtc { get; set; }
    public required string Classification { get; set; }
}
