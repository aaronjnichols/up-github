namespace UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

public class ConnectMailboxRequest
{
    public required string MailboxEmail { get; set; }
    public required string MailboxDisplayName { get; set; }
    public required string MailboxUserId { get; set; }
    public bool DeleteProcessedEmails { get; set; }
    public bool OnlyNewEmails { get; set; }
    public long? InitialImportStartUtc { get; set; }
}
