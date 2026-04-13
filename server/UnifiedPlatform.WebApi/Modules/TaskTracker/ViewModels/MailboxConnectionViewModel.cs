namespace UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

public class MailboxConnectionViewModel
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public required string MailboxEmail { get; set; }
    public string? MailboxDisplayName { get; set; }
    public bool DeleteProcessedEmails { get; set; }
    public bool OnlyNewEmails { get; set; }
    public long? InitialImportStartUtc { get; set; }
    public bool IsEnabled { get; set; }
    public long? LastPollUtc { get; set; }
    public required string ConnectedByDisplayName { get; set; }
    public long CreatedUtc { get; set; }
}
