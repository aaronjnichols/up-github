using Microsoft.EntityFrameworkCore;
using Microsoft.Graph.Models;
using UnifiedPlatform.Models;

namespace UnifiedPlatform.Common.Services;

public enum MailboxMessageImportClassification
{
    Task,
    Comment,
    ReferenceOnly
}

public sealed class MailboxMessageImportState
{
    private readonly HashSet<string> _processedMessageIds;
    private readonly HashSet<string> _taskConversationIds;

    private MailboxMessageImportState(HashSet<string> processedMessageIds, HashSet<string> taskConversationIds)
    {
        _processedMessageIds = processedMessageIds;
        _taskConversationIds = taskConversationIds;
    }

    public static async Task<MailboxMessageImportState> CreateAsync(
        UnifiedPlatformDataContext db,
        int? mailboxConnectionId,
        CancellationToken cancellationToken = default)
    {
        if (!mailboxConnectionId.HasValue)
        {
            return new MailboxMessageImportState([], []);
        }

        var connectionId = mailboxConnectionId.Value;
        var processedMessageIds = await db.TaskTrackerProcessedEmails
            .Where(item => item.MailboxConnectionId == connectionId)
            .Select(item => item.MessageId)
            .ToHashSetAsync(cancellationToken);

        var taskConversationIds = await (
            from processedEmail in db.TaskTrackerProcessedEmails
            join task in db.TaskTrackerTasks on processedEmail.TaskId equals task.Id
            where processedEmail.MailboxConnectionId == connectionId
                && processedEmail.TaskId != null
                && !task.IsDeleted
            select processedEmail.ConversationId)
            .ToHashSetAsync(cancellationToken);

        return new MailboxMessageImportState(processedMessageIds, taskConversationIds);
    }

    public MailboxMessageImportClassification Classify(Message message)
    {
        if (string.IsNullOrWhiteSpace(message.Id))
        {
            return MailboxMessageImportClassification.ReferenceOnly;
        }

        if (_processedMessageIds.Contains(message.Id))
        {
            return MailboxMessageImportClassification.ReferenceOnly;
        }

        return _taskConversationIds.Contains(GetConversationId(message))
            ? MailboxMessageImportClassification.Comment
            : MailboxMessageImportClassification.Task;
    }

    public void MarkImported(Message message, MailboxMessageImportClassification classification)
    {
        if (string.IsNullOrWhiteSpace(message.Id))
        {
            return;
        }

        _processedMessageIds.Add(message.Id);

        if (classification == MailboxMessageImportClassification.Task)
        {
            _taskConversationIds.Add(GetConversationId(message));
        }
    }

    public static string GetConversationId(Message message)
    {
        return message.ConversationId ?? message.Id ?? string.Empty;
    }
}
