using System.Net;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Graph.Models;
using Microsoft.Kiota.Abstractions;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.TaskTrackerSchema;
using UnifiedPlatform.Service.Services;
using EntraUser = UnifiedPlatform.Models.dboSchema.EntraUser;

namespace UnifiedPlatform.Service.Workers;

public class EmailToTaskWorker(
    IServiceScopeFactory scopeFactory,
    ITaskTrackerRealtimeNotifier taskTrackerRealtimeNotifier,
    ILogger<EmailToTaskWorker> logger) : BackgroundService
{
    private const string BootstrapContinuationPrefix = "bootstrap:";
    private const string ContainerName = "task-tracker-attachments";
    private static int MaxBootstrapMessages = 10_000;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan StartupDelay = TimeSpan.FromSeconds(15);
    private static readonly Regex OriginalMessageRegex = new(@"^-{2,}\s*Original Message\s*-{2,}$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex OnWroteRegex = new(@"^On\s.+\swrote:$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(StartupDelay, stoppingToken);
        logger.LogInformation("EmailToTaskWorker started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PollAllMailboxesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected error in EmailToTaskWorker");
            }

            await Task.Delay(PollInterval, stoppingToken);
        }
    }

    private async Task PollAllMailboxesAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<UnifiedPlatformDataContext>();

        var connections = await db.TaskTrackerProjectMailboxConnections
            .Where(connection => !connection.IsDeleted && connection.IsEnabled)
            .ToListAsync(cancellationToken);

        foreach (var connection in connections)
        {
            try
            {
                await PollSingleMailboxAsync(connection, scope.ServiceProvider, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Error polling mailbox {MailboxEmail} for project {ProjectId}",
                    connection.MailboxEmail,
                    connection.ProjectId);
            }
        }
    }

    private async Task PollSingleMailboxAsync(
        TaskTrackerProjectMailboxConnection connection,
        IServiceProvider services,
        CancellationToken cancellationToken)
    {
        var db = services.GetRequiredService<UnifiedPlatformDataContext>();
        var graph = services.GetRequiredService<IGraphServiceClientWrapper>();
        var fileService = services.GetRequiredService<IFileService>();
        var userService = services.GetRequiredService<IUserService>();
        var entraUserService = services.GetRequiredService<IEntraUserService>();
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var currentDeltaLink = connection.DeltaLink;

        try
        {
            if (IsBootstrapContinuation(connection.DeltaLink))
            {
                await BootstrapMailboxAsync(
                    connection,
                    db,
                    graph,
                    fileService,
                    userService,
                    entraUserService,
                    now,
                    connection.InitialImportStartUtc,
                    cancellationToken,
                    GetBootstrapContinuationLink(connection.DeltaLink));
                return;
            }

            if (string.IsNullOrWhiteSpace(connection.DeltaLink))
            {
                if (connection.OnlyNewEmails)
                {
                    var (initialMessages, initialDeltaLink) = await graph.InitializeMailboxMessagesDeltaAsync(connection.MailboxUserId, connection.CreatedUtc);
                    var importState = await MailboxMessageImportState.CreateAsync(db, connection.Id, cancellationToken);
                    var initialProcessingFailed = await ProcessBootstrapMessagesAsync(
                        initialMessages,
                        connection,
                        db,
                        graph,
                        fileService,
                        userService,
                        entraUserService,
                        importState,
                        cancellationToken);
                    if (initialProcessingFailed)
                    {
                        logger.LogWarning(
                            "Skipping delta initialization for mailbox {MailboxEmail} because one or more initial messages failed to process.",
                            connection.MailboxEmail);
                        return;
                    }

                    await UpdateConnectionStateAsync(
                        db,
                        connection.Id,
                        initialDeltaLink,
                        now,
                        nameof(EmailToTaskWorker),
                        cancellationToken);
                    return;
                }

                await BootstrapMailboxAsync(connection, db, graph, fileService, userService, entraUserService, now, connection.InitialImportStartUtc, cancellationToken);
                return;
            }

            var (messages, newDeltaLink) = await graph.GetMailboxMessagesDeltaAsync(connection.MailboxUserId, connection.DeltaLink);
            var processingFailed = false;

            foreach (var message in messages)
            {
                if (IsRemovedDeltaMessage(message))
                {
                    logger.LogDebug("Skipping removed delta message {MessageId} for mailbox {MailboxEmail}.", message.Id, connection.MailboxEmail);
                    continue;
                }

                try
                {
                    await ProcessMessageAsync(message, connection, db, graph, fileService, userService, entraUserService, cancellationToken);
                }
                catch (DbUpdateException ex) when (IsProcessedEmailDuplicate(ex))
                {
                    db.ChangeTracker.Clear();
                    logger.LogDebug("Message {MessageId} was already processed by another worker instance.", message.Id);
                }
                catch (Exception ex)
                {
                    processingFailed = true;
                    db.ChangeTracker.Clear();
                    logger.LogError(ex, "Error processing message {MessageId}", message.Id);
                }
            }

            if (processingFailed)
            {
                logger.LogWarning(
                    "Skipping delta advancement for mailbox {MailboxEmail} because one or more messages failed to process.",
                    connection.MailboxEmail);
                return;
            }

            await UpdateConnectionStateAsync(
                db,
                connection.Id,
                newDeltaLink ?? currentDeltaLink,
                now,
                nameof(EmailToTaskWorker),
                cancellationToken);
        }
        catch (ApiException ex) when (ex.ResponseStatusCode == (int)HttpStatusCode.Gone)
        {
            logger.LogWarning(
                "Delta link expired for mailbox {MailboxEmail}. Reinitializing from the last successful poll.",
                connection.MailboxEmail);

            await BootstrapMailboxAsync(
                connection,
                db,
                graph,
                fileService,
                userService,
                entraUserService,
                now,
                connection.LastPollUtc ?? connection.InitialImportStartUtc ?? connection.CreatedUtc,
                cancellationToken);
        }
    }

    private async Task ProcessMessageAsync(
        Message message,
        TaskTrackerProjectMailboxConnection connection,
        UnifiedPlatformDataContext db,
        IGraphServiceClientWrapper graph,
        IFileService fileService,
        IUserService userService,
        IEntraUserService entraUserService,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(message.Id) || IsRemovedDeltaMessage(message))
        {
            return;
        }

        var conversationId = message.ConversationId ?? message.Id;
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var receivedUtc = message.ReceivedDateTime.HasValue
            ? new DateTimeOffset(message.ReceivedDateTime.Value.UtcDateTime).ToUnixTimeMilliseconds()
            : now;

        var existingEntries = await db.TaskTrackerProcessedEmails
            .Where(processedEmail =>
                processedEmail.MailboxConnectionId == connection.Id
                && (processedEmail.MessageId == message.Id
                    || (processedEmail.ConversationId == conversationId && processedEmail.TaskId != null)))
            .OrderBy(processedEmail => processedEmail.Id)
            .ToListAsync(cancellationToken);

        if (existingEntries.Any(processedEmail => processedEmail.MessageId == message.Id))
        {
            await DeleteProcessedMessageIfNeededAsync(message, connection, graph);
            return;
        }

        var existingTaskEntry = existingEntries.FirstOrDefault(processedEmail =>
            processedEmail.ConversationId == conversationId && processedEmail.TaskId != null);

        if (existingTaskEntry?.TaskId is int taskId)
        {
            var targetTask = await db.TaskTrackerTasks
                .AsNoTracking()
                .FirstOrDefaultAsync(task => task.Id == taskId, cancellationToken);

            if (targetTask != null && !targetTask.IsDeleted)
            {
                await CreateCommentFromEmailAsync(
                    message,
                    taskId,
                    connection,
                    db,
                    graph,
                    fileService,
                    userService,
                    entraUserService,
                    conversationId,
                    receivedUtc,
                    now,
                    cancellationToken);
                await DeleteProcessedMessageIfNeededAsync(message, connection, graph);
                return;
            }
        }

        await CreateTaskFromEmailAsync(
            message,
            connection,
            db,
            graph,
            fileService,
            userService,
            entraUserService,
            conversationId,
            receivedUtc,
            now,
            cancellationToken);

        await DeleteProcessedMessageIfNeededAsync(message, connection, graph);
    }

    private async Task CreateTaskFromEmailAsync(
        Message message,
        TaskTrackerProjectMailboxConnection connection,
        UnifiedPlatformDataContext db,
        IGraphServiceClientWrapper graph,
        IFileService fileService,
        IUserService userService,
        IEntraUserService entraUserService,
        string conversationId,
        long receivedUtc,
        long now,
        CancellationToken cancellationToken)
    {
        var requestor = await ResolveTaskRequestorAsync(message, db, userService, entraUserService, cancellationToken);
        var task = new TaskTrackerTask
        {
            ProjectId = connection.ProjectId,
            OwnerEntraUserId = connection.ConnectedByEntraUserId,
            RequestorEntraUserId = requestor.RequestorEntraUserId,
            RequestorEmail = requestor.RequestorEmail,
            Title = GetTaskTitle(message.Subject),
            Description = HtmlToProseMirrorConverter.Convert(ToHtmlBody(message)),
            Priority = "Medium",
            Status = "To Do",
            CreatedUtc = now,
            CreatedBy = nameof(EmailToTaskWorker),
            ModifiedUtc = now,
            ModifiedBy = nameof(EmailToTaskWorker),
            IsDeleted = false
        };

        var uploadedAttachments = new List<ImportedAttachment>();
        var transaction = await TryBeginTransactionAsync(db, cancellationToken);
        try
        {
            db.TaskTrackerTasks.Add(task);
            await db.SaveChangesAsync(cancellationToken);

            if (message.HasAttachments == true)
            {
                uploadedAttachments = await ProcessAttachmentsAsync(
                    message.Id!,
                    connection.MailboxUserId,
                    task.Id,
                    db,
                    graph,
                    fileService,
                    cancellationToken);
            }

            db.TaskTrackerProcessedEmails.Add(CreateProcessedEmail(
                connection.Id,
                message,
                conversationId,
                receivedUtc,
                now,
                taskId: task.Id));
            TaskTrackerHistory.AddEntry(
                db,
                task.Id,
                connection.ConnectedByEntraUserId,
                TaskTrackerHistory.ChangeTypes.Created,
                TaskTrackerHistory.Fields.Source,
                null,
                TaskTrackerHistory.CreateSourceValue(TaskTrackerHistory.Sources.MailboxImport, connection.MailboxEmail),
                now);
            foreach (var attachment in uploadedAttachments)
            {
                TaskTrackerHistory.AddEntry(
                    db,
                    task.Id,
                    connection.ConnectedByEntraUserId,
                    TaskTrackerHistory.ChangeTypes.AddAttachment,
                    null,
                    null,
                    attachment.FileName,
                    now);
            }
            await db.SaveChangesAsync(cancellationToken);
            if (transaction != null) await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsProcessedEmailDuplicate(ex))
        {
            if (transaction != null)
            {
                await transaction.RollbackAsync(cancellationToken);
                await DeleteUploadedBlobsAsync(uploadedAttachments, fileService);
            }
            else
            {
                await DeleteCreatedTaskAsync(task.Id, db, fileService, cancellationToken);
            }
            HandleProcessedEmailDuplicate(db, message.Id);
            return;
        }
        catch
        {
            if (transaction != null)
            {
                await transaction.RollbackAsync(cancellationToken);
                await DeleteUploadedBlobsAsync(uploadedAttachments, fileService);
            }
            else
            {
                await DeleteCreatedTaskAsync(task.Id, db, fileService, cancellationToken);
            }
            throw;
        }
        finally
        {
            if (transaction != null) await transaction.DisposeAsync();
        }

        logger.LogInformation("Created task {TaskId} from mailbox {MailboxEmail}", task.Id, connection.MailboxEmail);
        await TryNotifyTaskCreatedAsync(connection.ProjectId, task.Id, connection.MailboxEmail, cancellationToken);
    }

    private async Task<(int? RequestorEntraUserId, string? RequestorEmail)> ResolveTaskRequestorAsync(
        Message message,
        UnifiedPlatformDataContext db,
        IUserService userService,
        IEntraUserService entraUserService,
        CancellationToken cancellationToken)
    {
        var senderEmail = message.From?.EmailAddress?.Address?.Trim();
        if (string.IsNullOrWhiteSpace(senderEmail))
        {
            return (null, null);
        }

        var matchedUser = await ResolveSenderEntraUserAsync(message, db, userService, entraUserService, cancellationToken);

        return matchedUser == null
            ? (null, senderEmail)
            : (matchedUser.Id, senderEmail);
    }

    private async Task CreateCommentFromEmailAsync(
        Message message,
        int taskId,
        TaskTrackerProjectMailboxConnection connection,
        UnifiedPlatformDataContext db,
        IGraphServiceClientWrapper graph,
        IFileService fileService,
        IUserService userService,
        IEntraUserService entraUserService,
        string conversationId,
        long receivedUtc,
        long now,
        CancellationToken cancellationToken)
    {
        var (authorEntraUserId, senderDisplayText) = await ResolveEmailAuthorAsync(message, connection, db, userService, entraUserService, cancellationToken);
        var contentHtml = await BuildCommentHtmlAsync(message, connection, db, conversationId, senderDisplayText, cancellationToken);

        var comment = new TaskTrackerTaskComment
        {
            TaskId = taskId,
            AuthorEntraUserId = authorEntraUserId,
            Content = HtmlToProseMirrorConverter.Convert(contentHtml),
            CreatedUtc = now,
            CreatedBy = nameof(EmailToTaskWorker),
            ModifiedUtc = now,
            ModifiedBy = nameof(EmailToTaskWorker),
            IsDeleted = false
        };

        var uploadedAttachments = new List<ImportedAttachment>();
        var transaction = await TryBeginTransactionAsync(db, cancellationToken);
        try
        {
            db.TaskTrackerTaskComments.Add(comment);
            await db.SaveChangesAsync(cancellationToken);

            if (message.HasAttachments == true)
            {
                uploadedAttachments = await ProcessAttachmentsAsync(
                    message.Id!,
                    connection.MailboxUserId,
                    taskId,
                    db,
                    graph,
                    fileService,
                    cancellationToken);
            }

            db.TaskTrackerProcessedEmails.Add(CreateProcessedEmail(
                connection.Id,
                message,
                conversationId,
                receivedUtc,
                now,
                taskId,
                comment.Id));
            foreach (var attachment in uploadedAttachments)
            {
                TaskTrackerHistory.AddEntry(
                    db,
                    taskId,
                    connection.ConnectedByEntraUserId,
                    TaskTrackerHistory.ChangeTypes.AddAttachment,
                    null,
                    null,
                    attachment.FileName,
                    now);
            }
            await db.SaveChangesAsync(cancellationToken);
            if (transaction != null) await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsProcessedEmailDuplicate(ex))
        {
            if (transaction != null)
            {
                await transaction.RollbackAsync(cancellationToken);
                await DeleteUploadedBlobsAsync(uploadedAttachments, fileService);
            }
            else
            {
                await DeleteCreatedCommentAsync(comment.Id, db, cancellationToken);
                await DeleteTaskAttachmentsAsync(taskId, uploadedAttachments.Select(attachment => attachment.Id).ToList(), db, fileService, cancellationToken);
            }
            HandleProcessedEmailDuplicate(db, message.Id);
            return;
        }
        catch
        {
            if (transaction != null)
            {
                await transaction.RollbackAsync(cancellationToken);
                await DeleteUploadedBlobsAsync(uploadedAttachments, fileService);
            }
            else
            {
                await DeleteCreatedCommentAsync(comment.Id, db, cancellationToken);
                await DeleteTaskAttachmentsAsync(taskId, uploadedAttachments.Select(attachment => attachment.Id).ToList(), db, fileService, cancellationToken);
            }
            throw;
        }
        finally
        {
            if (transaction != null) await transaction.DisposeAsync();
        }

        logger.LogInformation("Created comment on task {TaskId} from mailbox {MailboxEmail}", taskId, connection.MailboxEmail);
        await TryNotifyCommentCreatedAsync(connection.ProjectId, taskId, comment.Id, connection.MailboxEmail, cancellationToken);
    }

    private async Task<string> BuildCommentHtmlAsync(
        Message message,
        TaskTrackerProjectMailboxConnection connection,
        UnifiedPlatformDataContext db,
        string conversationId,
        string? senderDisplayText,
        CancellationToken cancellationToken)
    {
        var bodyHtml = ToHtmlBody(message);
        var priorImportedComments = await db.TaskTrackerProcessedEmails
            .Where(processedEmail =>
                processedEmail.MailboxConnectionId == connection.Id
                && processedEmail.ConversationId == conversationId
                && processedEmail.CommentId != null)
            .Select(processedEmail => new ImportedCommentMetadata(
                processedEmail.Comment!.CreatedUtc,
                processedEmail.Comment.ModifiedUtc,
                processedEmail.Comment.ModifiedBy))
            .ToListAsync(cancellationToken);

        var commentHtml = CanTrimConversationHistory(priorImportedComments)
            ? TryExtractLatestReplyHtml(bodyHtml) ?? bodyHtml
            : bodyHtml;

        return string.IsNullOrWhiteSpace(senderDisplayText)
            ? commentHtml
            : $"<p><strong>Email reply from:</strong> {WebUtility.HtmlEncode(senderDisplayText)}</p>{commentHtml}";
    }

    private static bool CanTrimConversationHistory(IReadOnlyCollection<ImportedCommentMetadata> priorImportedComments)
    {
        return priorImportedComments.All(comment =>
            comment.ModifiedUtc == comment.CreatedUtc
            && string.Equals(comment.ModifiedBy, nameof(EmailToTaskWorker), StringComparison.Ordinal));
    }

    private static string? TryExtractLatestReplyHtml(string html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var document = new HtmlDocument();
        document.LoadHtml(html);

        var root = document.DocumentNode.SelectSingleNode("//body") ?? document.DocumentNode;
        var boundary = FindReplyBoundaryNode(root);
        if (boundary == null || boundary == root)
        {
            return null;
        }

        RemoveBoundaryAndFollowingContent(boundary, root);

        var trimmedHtml = root.InnerHtml.Trim();
        return string.IsNullOrWhiteSpace(trimmedHtml) ? null : trimmedHtml;
    }

    private static HtmlNode? FindReplyBoundaryNode(HtmlNode root)
    {
        foreach (var node in root.Descendants())
        {
            if (node.NodeType != HtmlNodeType.Element)
            {
                continue;
            }

            if (HasReplyWrapperClass(node)
                || IsQuotedBlock(node)
                || HasReplyMarkerText(node)
                || IsOutlookSeparator(node))
            {
                return node;
            }
        }

        return null;
    }

    private static bool HasReplyWrapperClass(HtmlNode node)
    {
        return node.GetClasses().Any(cssClass =>
            string.Equals(cssClass, "gmail_quote", StringComparison.OrdinalIgnoreCase)
            || string.Equals(cssClass, "gmail_attr", StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsQuotedBlock(HtmlNode node)
    {
        return string.Equals(node.Name, "blockquote", StringComparison.OrdinalIgnoreCase)
            && string.Equals(node.GetAttributeValue("type", string.Empty), "cite", StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasReplyMarkerText(HtmlNode node)
    {
        var normalizedText = NormalizeReplyMarkerText(node.InnerText);
        if (string.IsNullOrWhiteSpace(normalizedText))
        {
            return false;
        }

        return OriginalMessageRegex.IsMatch(normalizedText)
            || OnWroteRegex.IsMatch(normalizedText)
            || IsOutlookHeaderBlock(normalizedText);
    }

    private static bool IsOutlookSeparator(HtmlNode node)
    {
        if (!string.Equals(node.Name, "hr", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return IsOutlookHeaderBlock(GetSiblingTextSnapshot(node.NextSibling, 3));
    }

    private static bool IsOutlookHeaderBlock(string normalizedText)
    {
        return normalizedText.StartsWith("From:", StringComparison.OrdinalIgnoreCase)
            && (normalizedText.Contains("Sent:", StringComparison.OrdinalIgnoreCase)
                || normalizedText.Contains("Date:", StringComparison.OrdinalIgnoreCase))
            && normalizedText.Contains("To:", StringComparison.OrdinalIgnoreCase)
            && normalizedText.Contains("Subject:", StringComparison.OrdinalIgnoreCase);
    }

    private static string GetSiblingTextSnapshot(HtmlNode? startNode, int maxSiblings)
    {
        var segments = new List<string>();
        var current = startNode;
        var remaining = maxSiblings;

        while (current != null && remaining-- > 0)
        {
            var normalizedText = NormalizeReplyMarkerText(current.InnerText);
            if (!string.IsNullOrWhiteSpace(normalizedText))
            {
                segments.Add(normalizedText);
            }

            current = current.NextSibling;
        }

        return string.Join(" ", segments);
    }

    private static string NormalizeReplyMarkerText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        return Regex.Replace(WebUtility.HtmlDecode(text), @"\s+", " ").Trim();
    }

    private static void RemoveBoundaryAndFollowingContent(HtmlNode boundary, HtmlNode root)
    {
        var current = boundary;
        while (current.ParentNode != null && current != root)
        {
            var nextSibling = current.NextSibling;
            while (nextSibling != null)
            {
                var siblingToRemove = nextSibling;
                nextSibling = nextSibling.NextSibling;
                siblingToRemove.Remove();
            }

            var parent = current.ParentNode;
            current.Remove();
            current = parent;
        }
    }

    private async Task TryNotifyTaskCreatedAsync(int projectId, int taskId, string mailboxEmail, CancellationToken cancellationToken)
    {
        try
        {
            await taskTrackerRealtimeNotifier.NotifyTaskCreatedAsync(
                projectId,
                taskId,
                $"Mailbox:{mailboxEmail}",
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Failed to send realtime task-created notification for task {TaskId} from mailbox {MailboxEmail}",
                taskId,
                mailboxEmail);
        }
    }

    private async Task TryNotifyCommentCreatedAsync(
        int projectId,
        int taskId,
        int commentId,
        string mailboxEmail,
        CancellationToken cancellationToken)
    {
        try
        {
            await taskTrackerRealtimeNotifier.NotifyCommentCreatedAsync(
                projectId,
                taskId,
                commentId,
                $"Mailbox:{mailboxEmail}",
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Failed to send realtime comment-created notification for task {TaskId} comment {CommentId} from mailbox {MailboxEmail}",
                taskId,
                commentId,
                mailboxEmail);
        }
    }

    private async Task DeleteProcessedMessageIfNeededAsync(
        Message message,
        TaskTrackerProjectMailboxConnection connection,
        IGraphServiceClientWrapper graph)
    {
        if (!connection.DeleteProcessedEmails || string.IsNullOrWhiteSpace(message.Id))
        {
            return;
        }

        try
        {
            await graph.DeleteMailboxMessageAsync(connection.MailboxUserId, message.Id);
        }
        catch (ApiException ex) when (ex.ResponseStatusCode == (int)HttpStatusCode.NotFound)
        {
        }
        catch (ApiException ex)
        {
            logger.LogWarning(
                ex,
                "Failed to delete processed mailbox message {MessageId} from {MailboxEmail}. Import will continue because the message was already recorded.",
                message.Id,
                connection.MailboxEmail);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Unexpected error deleting processed mailbox message {MessageId} from {MailboxEmail}. Import will continue because the message was already recorded.",
                message.Id,
                connection.MailboxEmail);
        }
    }

    private async Task<(int AuthorEntraUserId, string? SenderDisplayText)> ResolveEmailAuthorAsync(
        Message message,
        TaskTrackerProjectMailboxConnection connection,
        UnifiedPlatformDataContext db,
        IUserService userService,
        IEntraUserService entraUserService,
        CancellationToken cancellationToken)
    {
        var matchedUser = await ResolveSenderEntraUserAsync(message, db, userService, entraUserService, cancellationToken);
        if (matchedUser != null)
        {
            return (matchedUser.Id, null);
        }

        var senderEmail = message.From?.EmailAddress?.Address?.Trim();
        var senderLabel = message.From?.EmailAddress?.Name ?? senderEmail ?? "Unknown sender";
        return (connection.ConnectedByEntraUserId, senderLabel);
    }

    private async Task<EntraUser?> ResolveSenderEntraUserAsync(
        Message message,
        UnifiedPlatformDataContext db,
        IUserService userService,
        IEntraUserService entraUserService,
        CancellationToken cancellationToken)
    {
        var senderEmail = message.From?.EmailAddress?.Address?.Trim();
        if (string.IsNullOrWhiteSpace(senderEmail))
        {
            return null;
        }

        var normalizedEmail = senderEmail.ToLowerInvariant();
        var matchedUser = await db.EntraUsers.FirstOrDefaultAsync(user =>
                !user.IsDeleted
                && ((user.Email != null && user.Email.ToLower() == normalizedEmail)
                    || (user.UserPrincipalName != null && user.UserPrincipalName.ToLower() == normalizedEmail)),
            cancellationToken);

        if (matchedUser != null)
        {
            return matchedUser;
        }

        var userId = await userService.GetUserIdAsync(senderEmail);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        var userDetails = await userService.GetUserDetailsAsync(senderEmail);
        var resolvedEmail = userDetails?.Email ?? senderEmail;
        var resolvedDisplayName = userDetails?.DisplayName ?? message.From?.EmailAddress?.Name ?? senderEmail;

        return await entraUserService.GetOrCreateUserAsync(userId, resolvedEmail, resolvedDisplayName, cancellationToken);
    }

    private async Task<List<ImportedAttachment>> ProcessAttachmentsAsync(
        string messageId,
        string mailboxUserId,
        int taskId,
        UnifiedPlatformDataContext db,
        IGraphServiceClientWrapper graph,
        IFileService fileService,
        CancellationToken cancellationToken)
    {
        var task = await db.TaskTrackerTasks
            .Include(item => item.FileAttachments)
            .FirstAsync(item => item.Id == taskId, cancellationToken);
        var attachments = await graph.GetMessageAttachmentsAsync(mailboxUserId, messageId);
        var uploadedAttachments = new List<ImportedAttachment>();

        try
        {
            foreach (var attachment in attachments.OfType<FileAttachment>())
            {
                if (attachment.ContentBytes == null || attachment.ContentBytes.Length == 0)
                {
                    continue;
                }

                if (attachment.IsInline == true)
                {
                    continue;
                }

                if (attachment.Size.HasValue && attachment.Size.Value > 25 * 1024 * 1024)
                {
                    logger.LogWarning(
                        "Skipping attachment {AttachmentName} on message {MessageId} because it exceeds 25MB.",
                        attachment.Name,
                        messageId);
                    continue;
                }

                var uploaded = await fileService.UploadAttachment(
                    ContainerName,
                    new FileContent
                    {
                        FileName = attachment.Name ?? "attachment",
                        ContentType = attachment.ContentType ?? "application/octet-stream",
                        Bytes = attachment.ContentBytes
                    },
                    null);
                uploadedAttachments.Add(new ImportedAttachment(uploaded.Id, uploaded.FileName));

                var uploadedEntity = await db.FileAttachments.FirstAsync(file => file.Id == uploaded.Id, cancellationToken);
                if (task.FileAttachments.All(file => file.Id != uploadedEntity.Id))
                {
                    task.FileAttachments.Add(uploadedEntity);
                }
            }

            await db.SaveChangesAsync(cancellationToken);
            return uploadedAttachments;
        }
        catch
        {
            foreach (var uploadedAttachment in uploadedAttachments)
            {
                try
                {
                    await fileService.DeleteAttachment(ContainerName, uploadedAttachment.Id);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Failed to clean up attachment {AttachmentId} after processing error.", uploadedAttachment.Id);
                }
            }

            throw;
        }
    }

    private async Task BootstrapMailboxAsync(
        TaskTrackerProjectMailboxConnection connection,
        UnifiedPlatformDataContext db,
        IGraphServiceClientWrapper graph,
        IFileService fileService,
        IUserService userService,
        IEntraUserService entraUserService,
        long now,
        long? receivedFromUtc,
        CancellationToken cancellationToken,
        string? continuationLink = null)
    {
        var importState = await MailboxMessageImportState.CreateAsync(db, connection.Id, cancellationToken);
        var processingFailed = false;
        var remaining = MaxBootstrapMessages;
        var nextPageLink = continuationLink;

        while (remaining > 0)
        {
            var (pageMessages, pageNextLink) = await graph.GetMailboxMessagesPageAsync(
                connection.MailboxUserId,
                receivedFromUtc,
                newestFirst: false,
                top: remaining,
                includeBody: true,
                nextLink: nextPageLink);
            var messages = pageMessages ?? [];
            if (messages.Count == 0)
            {
                nextPageLink = pageNextLink;
                break;
            }

            processingFailed |= await ProcessBootstrapMessagesAsync(
                messages,
                connection,
                db,
                graph,
                fileService,
                userService,
                entraUserService,
                importState,
                cancellationToken);

            remaining -= messages.Count;
            nextPageLink = pageNextLink;
            if (string.IsNullOrWhiteSpace(nextPageLink))
            {
                break;
            }
        }

        if (processingFailed)
        {
            logger.LogWarning(
                "Skipping delta initialization for mailbox {MailboxEmail} because one or more bootstrap messages failed to process.",
                connection.MailboxEmail);
            return;
        }

        if (!string.IsNullOrWhiteSpace(nextPageLink))
        {
            await UpdateConnectionStateAsync(
                db,
                connection.Id,
                CreateBootstrapContinuationLink(nextPageLink),
                now,
                nameof(EmailToTaskWorker),
                cancellationToken);
            return;
        }

        var (initialDeltaMessages, newDeltaLink) = await graph.InitializeMailboxMessagesDeltaAsync(connection.MailboxUserId, receivedFromUtc);
        var deltaMessages = initialDeltaMessages ?? [];
        processingFailed |= await ProcessBootstrapMessagesAsync(
            deltaMessages,
            connection,
            db,
            graph,
            fileService,
            userService,
            entraUserService,
            importState,
            cancellationToken);
        if (processingFailed)
        {
            logger.LogWarning(
                "Skipping delta advancement for mailbox {MailboxEmail} because one or more delta initialization messages failed to process.",
                connection.MailboxEmail);
            return;
        }

        await UpdateConnectionStateAsync(
            db,
            connection.Id,
            newDeltaLink,
            now,
            nameof(EmailToTaskWorker),
            cancellationToken);
    }

    private async Task<bool> ProcessBootstrapMessagesAsync(
        IReadOnlyCollection<Message> messages,
        TaskTrackerProjectMailboxConnection connection,
        UnifiedPlatformDataContext db,
        IGraphServiceClientWrapper graph,
        IFileService fileService,
        IUserService userService,
        IEntraUserService entraUserService,
        MailboxMessageImportState importState,
        CancellationToken cancellationToken)
    {
        var processingFailed = false;

        foreach (var message in messages)
        {
            var classification = importState.Classify(message);
            if (classification == MailboxMessageImportClassification.ReferenceOnly)
            {
                await DeleteProcessedMessageIfNeededAsync(message, connection, graph);
                continue;
            }

            try
            {
                await ProcessMessageAsync(message, connection, db, graph, fileService, userService, entraUserService, cancellationToken);
                importState.MarkImported(message, classification);
            }
            catch (DbUpdateException ex) when (IsProcessedEmailDuplicate(ex))
            {
                db.ChangeTracker.Clear();
                logger.LogDebug("Message {MessageId} was already processed during mailbox bootstrap.", message.Id);
            }
            catch (Exception ex)
            {
                processingFailed = true;
                db.ChangeTracker.Clear();
                logger.LogError(ex, "Error bootstrapping message {MessageId}", message.Id);
            }
        }

        return processingFailed;
    }

    private static bool IsBootstrapContinuation(string? deltaLink)
    {
        return !string.IsNullOrWhiteSpace(deltaLink)
            && deltaLink.StartsWith(BootstrapContinuationPrefix, StringComparison.Ordinal);
    }

    private static string CreateBootstrapContinuationLink(string nextLink)
    {
        return $"{BootstrapContinuationPrefix}{nextLink}";
    }

    private static string GetBootstrapContinuationLink(string? deltaLink)
    {
        return deltaLink![BootstrapContinuationPrefix.Length..];
    }

    private static string ToHtmlBody(Message message)
    {
        if (message.Body?.ContentType == BodyType.Html)
        {
            return message.Body.Content ?? string.Empty;
        }

        var encodedText = WebUtility.HtmlEncode(message.Body?.Content ?? string.Empty).Replace("\n", "<br>");
        return $"<p>{encodedText}</p>";
    }

    private static bool IsProcessedEmailDuplicate(DbUpdateException exception)
    {
        if (exception.InnerException is ProcessedEmailDuplicateException)
        {
            return true;
        }

        var sqlException = exception.InnerException as SqlException;
        return sqlException?.Number is 2601 or 2627
            && sqlException.Message.Contains("IX_ProcessedEmails_MessageId", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsRemovedDeltaMessage(Message message)
    {
        return message.AdditionalData?.ContainsKey("@removed") == true;
    }

    private static string GetTaskTitle(string? subject)
    {
        var normalizedSubject = string.IsNullOrWhiteSpace(subject) ? "No Subject" : subject.Trim();
        return normalizedSubject.Length > 200 ? normalizedSubject[..200] : normalizedSubject;
    }

    private static TaskTrackerProcessedEmail CreateProcessedEmail(
        int mailboxConnectionId,
        Message message,
        string conversationId,
        long receivedUtc,
        long processedUtc,
        int? taskId = null,
        int? commentId = null)
    {
        return new TaskTrackerProcessedEmail
        {
            MailboxConnectionId = mailboxConnectionId,
            MessageId = message.Id!,
            ConversationId = conversationId,
            InternetMessageId = message.InternetMessageId,
            TaskId = taskId,
            CommentId = commentId,
            Subject = message.Subject,
            SenderEmail = message.From?.EmailAddress?.Address,
            ReceivedUtc = receivedUtc,
            ProcessedUtc = processedUtc
        };
    }

    private static async Task DeleteCreatedCommentAsync(
        int commentId,
        UnifiedPlatformDataContext db,
        CancellationToken cancellationToken)
    {
        db.ChangeTracker.Clear();
        var savedComment = await db.TaskTrackerTaskComments.FirstOrDefaultAsync(item => item.Id == commentId, cancellationToken);
        if (savedComment == null)
        {
            return;
        }

        db.TaskTrackerTaskComments.Remove(savedComment);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task DeleteTaskAttachmentsAsync(
        int taskId,
        IReadOnlyCollection<int> attachmentIds,
        UnifiedPlatformDataContext db,
        IFileService fileService,
        CancellationToken cancellationToken)
    {
        if (attachmentIds.Count == 0)
        {
            return;
        }

        db.ChangeTracker.Clear();
        var task = await db.TaskTrackerTasks
            .Include(item => item.FileAttachments)
            .FirstOrDefaultAsync(item => item.Id == taskId, cancellationToken);
        if (task == null)
        {
            return;
        }

        var attachmentsToDelete = task.FileAttachments
            .Where(item => attachmentIds.Contains(item.Id))
            .ToList();
        if (attachmentsToDelete.Count == 0)
        {
            return;
        }

        foreach (var attachment in attachmentsToDelete)
        {
            task.FileAttachments.Remove(attachment);
        }

        await db.SaveChangesAsync(cancellationToken);

        foreach (var attachment in attachmentsToDelete)
        {
            await fileService.DeleteAttachment(ContainerName, attachment.Id);
        }
    }

    private static async Task DeleteCreatedTaskAsync(
        int taskId,
        UnifiedPlatformDataContext db,
        IFileService fileService,
        CancellationToken cancellationToken)
    {
        db.ChangeTracker.Clear();
        var savedTask = await db.TaskTrackerTasks
            .Include(item => item.FileAttachments)
            .FirstOrDefaultAsync(item => item.Id == taskId, cancellationToken);
        if (savedTask == null)
        {
            return;
        }

        var savedAttachmentIds = savedTask.FileAttachments.Select(item => item.Id).ToList();
        if (savedAttachmentIds.Count > 0)
        {
            savedTask.FileAttachments.Clear();
            await db.SaveChangesAsync(cancellationToken);

            foreach (var attachmentId in savedAttachmentIds)
            {
                await fileService.DeleteAttachment(ContainerName, attachmentId);
            }
        }

        db.TaskTrackerTasks.Remove(savedTask);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task<IDbContextTransaction?> TryBeginTransactionAsync(UnifiedPlatformDataContext db, CancellationToken cancellationToken)
    {
        try
        {
            return await db.Database.BeginTransactionAsync(cancellationToken);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private async Task DeleteUploadedBlobsAsync(List<ImportedAttachment> attachments, IFileService fileService)
    {
        foreach (var attachment in attachments)
        {
            try
            {
                await fileService.DeleteAttachment(ContainerName, attachment.Id);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to clean up attachment {AttachmentId} after processing error.", attachment.Id);
            }
        }
    }

    private void HandleProcessedEmailDuplicate(UnifiedPlatformDataContext db, string? messageId)
    {
        db.ChangeTracker.Clear();
        logger.LogDebug("Message {MessageId} was already processed by another worker instance.", messageId);
    }

    private static async Task UpdateConnectionStateAsync(
        UnifiedPlatformDataContext db,
        int connectionId,
        string? deltaLink,
        long? lastPollUtc,
        string modifiedBy,
        CancellationToken cancellationToken)
    {
        var connection = await db.TaskTrackerProjectMailboxConnections
            .FirstAsync(item => item.Id == connectionId, cancellationToken);

        var modifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        connection.DeltaLink = deltaLink;
        connection.LastPollUtc = lastPollUtc;
        connection.ModifiedUtc = modifiedUtc;
        connection.ModifiedBy = modifiedBy;
        await db.SaveChangesAsync(cancellationToken);
    }

    private sealed record ImportedAttachment(int Id, string FileName);
    private sealed record ImportedCommentMetadata(long CreatedUtc, long ModifiedUtc, string ModifiedBy);
}

public sealed class ProcessedEmailDuplicateException(string message) : Exception(message);
