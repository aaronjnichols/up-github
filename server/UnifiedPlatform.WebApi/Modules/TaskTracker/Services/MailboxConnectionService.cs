using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Graph.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TaskTrackerSchema;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services;

public class MailboxConnectionService(
    UnifiedPlatformDataContext context,
    ICurrentUserService currentUserService,
    IClaimsService claimsService,
    IEntraUserService entraUserService,
    IGraphServiceClientWrapper graphServiceClientWrapper,
    IUserService userService) : IMailboxConnectionService
{
    private const int MaxPreviewMessages = 500;

    public async Task<MailboxConnectionViewModel?> GetConnectionAsync(int projectId)
    {
        var currentEntraUserId = await GetCurrentEntraUserIdAsync();
        await EnsureProjectMailboxAccessAsync(projectId, currentEntraUserId);

        var connection = await context.TaskTrackerProjectMailboxConnections
            .Include(item => item.ConnectedByEntraUser)
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.ProjectId == projectId && !item.IsDeleted);

        return connection == null ? null : MapToViewModel(connection);
    }

    public async Task<MailboxConnectionViewModel> ConnectMailboxAsync(int projectId, ConnectMailboxRequest request)
    {
        var currentEntraUserId = await GetCurrentEntraUserIdAsync();
        await EnsureProjectMailboxAccessAsync(projectId, currentEntraUserId);
        await EnsureMailboxIsSharedAsync(request.MailboxUserId, request.MailboxEmail);

        var existingConnection = await context.TaskTrackerProjectMailboxConnections
            .AnyAsync(item => item.ProjectId == projectId && !item.IsDeleted);
        if (existingConnection)
        {
            throw new InvalidOperationException("A mailbox is already connected to this project.");
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var currentUser = currentUserService.GetCurrentUser() ?? "Unknown";
        var connection = new TaskTrackerProjectMailboxConnection();
        connection.ProjectId = projectId;
        connection.MailboxEmail = request.MailboxEmail;
        connection.MailboxDisplayName = request.MailboxDisplayName;
        connection.MailboxUserId = request.MailboxUserId;
        connection.ConnectedByEntraUserId = currentEntraUserId;
        connection.DeleteProcessedEmails = request.DeleteProcessedEmails;
        connection.OnlyNewEmails = request.OnlyNewEmails;
        connection.InitialImportStartUtc = request.OnlyNewEmails ? null : request.InitialImportStartUtc;
        connection.IsEnabled = true;
        connection.DeltaLink = null;
        connection.LastPollUtc = null;
        connection.CreatedUtc = now;
        connection.CreatedBy = currentUser;
        connection.ModifiedUtc = now;
        connection.ModifiedBy = currentUser;
        connection.IsDeleted = false;

        foreach (var trackedDeletedConnection in context.ChangeTracker.Entries<TaskTrackerProjectMailboxConnection>()
                     .Where(entry => entry.Entity.ProjectId == projectId && entry.Entity.IsDeleted)
                     .ToList())
        {
            trackedDeletedConnection.State = EntityState.Detached;
        }

        context.TaskTrackerProjectMailboxConnections.Add(connection);
        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new InvalidOperationException("A mailbox is already connected to this project.");
        }
        await context.Entry(connection).Reference(item => item.ConnectedByEntraUser).LoadAsync();

        return MapToViewModel(connection);
    }

    public async Task<MailboxPreviewResponse> PreviewMailboxAsync(int projectId, MailboxPreviewRequest request)
    {
        var currentEntraUserId = await GetCurrentEntraUserIdAsync();
        await EnsureProjectMailboxAccessAsync(projectId, currentEntraUserId);
        await EnsureMailboxIsSharedAsync(request.MailboxUserId, request.MailboxEmail);

        var candidateConnectionId = await context.TaskTrackerProjectMailboxConnections
            .Where(item => item.ProjectId == projectId && !item.IsDeleted)
            .Select(item => (int?)item.Id)
            .FirstOrDefaultAsync();

        if (request.OnlyNewEmails)
        {
            var sampleMessages = await graphServiceClientWrapper.GetMailboxMessagesAsync(
                request.MailboxUserId,
                newestFirst: true,
                top: 5);

            return new MailboxPreviewResponse
            {
                SampleMode = "referenceOnly",
                TaskCount = 0,
                SampleEmails = sampleMessages
                    .Select(message => MapSampleEmail(message, "reference-only"))
                    .ToList()
            };
        }

        var messages = await graphServiceClientWrapper.GetMailboxMessagesAsync(
            request.MailboxUserId,
            request.InitialImportStartUtc,
            newestFirst: true,
            top: MaxPreviewMessages);
        var importState = await MailboxMessageImportState.CreateAsync(context, candidateConnectionId);
        var classifications = new Dictionary<string, MailboxMessageImportClassification>();

        foreach (var message in messages
                     .OrderBy(message => message.ReceivedDateTime ?? DateTimeOffset.MinValue)
                     .ThenBy(message => message.Id))
        {
            var classification = importState.Classify(message);
            if (!string.IsNullOrWhiteSpace(message.Id))
            {
                classifications[message.Id] = classification;
            }

            if (classification != MailboxMessageImportClassification.ReferenceOnly)
            {
                importState.MarkImported(message, classification);
            }
        }

        return new MailboxPreviewResponse
        {
            SampleMode = "importable",
            TaskCount = classifications.Values.Count(value => value == MailboxMessageImportClassification.Task),
            SampleEmails = messages
                .Take(5)
                .Select(message => MapSampleEmail(
                    message,
                    classifications.TryGetValue(message.Id ?? string.Empty, out var classification)
                        ? MapClassification(classification)
                        : "reference-only"))
                .ToList()
        };
    }

    public async Task<MailboxConnectionViewModel> UpdateMailboxAsync(int projectId, UpdateMailboxConnectionRequest request)
    {
        var currentEntraUserId = await GetCurrentEntraUserIdAsync();
        await EnsureProjectMailboxAccessAsync(projectId, currentEntraUserId);

        var connection = await context.TaskTrackerProjectMailboxConnections
            .Include(item => item.ConnectedByEntraUser)
            .FirstOrDefaultAsync(item => item.ProjectId == projectId && !item.IsDeleted)
            ?? throw new InvalidOperationException("No mailbox is connected to this project.");

        connection.DeleteProcessedEmails = request.DeleteProcessedEmails;
        connection.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        connection.ModifiedBy = currentUserService.GetCurrentUser() ?? "Unknown";
        await context.SaveChangesAsync();

        return MapToViewModel(connection);
    }

    public async Task DisconnectMailboxAsync(int projectId)
    {
        var currentEntraUserId = await GetCurrentEntraUserIdAsync();
        await EnsureProjectMailboxAccessAsync(projectId, currentEntraUserId);

        var connection = await context.TaskTrackerProjectMailboxConnections
            .FirstOrDefaultAsync(item => item.ProjectId == projectId && !item.IsDeleted);
        if (connection == null)
        {
            return;
        }

        connection.IsDeleted = true;
        connection.IsEnabled = false;
        connection.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        connection.ModifiedBy = currentUserService.GetCurrentUser() ?? "Unknown";
        await context.SaveChangesAsync();
    }

    public async Task<List<SharedMailboxSearchResult>> SearchSharedMailboxesAsync(int projectId, string searchTerm)
    {
        var currentEntraUserId = await GetCurrentEntraUserIdAsync();
        await EnsureProjectMailboxAccessAsync(projectId, currentEntraUserId);

        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return [];
        }

        var results = await graphServiceClientWrapper.SearchSharedMailboxesAsync(searchTerm.Trim());
        return results
            .Select(item => new SharedMailboxSearchResult
            {
                Id = item.Id,
                DisplayName = item.DisplayName,
                Email = item.Mail
            })
            .ToList();
    }

    private async Task EnsureProjectMailboxAccessAsync(int projectId, int entraUserId)
    {
        var isProjectMember = await context.TaskTrackerProjectMembers.AnyAsync(item =>
            item.ProjectId == projectId
            && item.EntraUserId == entraUserId
            && !item.IsDeleted);

        if (!isProjectMember)
        {
            throw new UnauthorizedAccessException("You must be a member of this project to manage mailbox connections.");
        }

        var username = currentUserService.GetCurrentUser();
        var hasExchangeAdminClaim = await claimsService.HasClaimAsync(
            username,
            ModuleRoleType.ExchangeAdmin.ToClaimName("TaskTracker"));

        if (!hasExchangeAdminClaim)
        {
            throw new UnauthorizedAccessException("You must be a Task Tracker ExchangeAdmin to manage mailbox connections.");
        }
    }

    private async Task EnsureMailboxIsSharedAsync(string mailboxUserId, string? mailboxEmail)
    {
        if (!await graphServiceClientWrapper.IsSharedMailboxAsync(mailboxUserId))
        {
            throw new InvalidOperationException($"Mailbox '{mailboxEmail ?? mailboxUserId}' is not a shared mailbox.");
        }
    }

    private async Task<int> GetCurrentEntraUserIdAsync()
    {
        var userId = currentUserService.GetCurrentUserId();
        var username = currentUserService.GetCurrentUser();

        if (userId == username)
        {
            userId = await userService.GetUserIdAsync(username) ?? userId;
        }

        var userDetails = await userService.GetUserDetailsAsync(username);
        var email = userDetails?.Email ?? username;
        var displayName = userDetails?.DisplayName ?? username;

        var entraUser = await entraUserService.GetOrCreateUserAsync(userId, email, displayName);
        return entraUser.Id;
    }

    private static MailboxConnectionViewModel MapToViewModel(TaskTrackerProjectMailboxConnection connection)
    {
        return new MailboxConnectionViewModel
        {
            Id = connection.Id,
            ProjectId = connection.ProjectId,
            MailboxEmail = connection.MailboxEmail,
            MailboxDisplayName = connection.MailboxDisplayName,
            DeleteProcessedEmails = connection.DeleteProcessedEmails,
            OnlyNewEmails = connection.OnlyNewEmails,
            InitialImportStartUtc = connection.InitialImportStartUtc,
            IsEnabled = connection.IsEnabled,
            LastPollUtc = connection.LastPollUtc,
            ConnectedByDisplayName = connection.ConnectedByEntraUser.DisplayName,
            CreatedUtc = connection.CreatedUtc
        };
    }

    private static MailboxPreviewSampleEmailViewModel MapSampleEmail(Message message, string classification)
    {
        return new MailboxPreviewSampleEmailViewModel
        {
            MessageId = message.Id,
            Subject = message.Subject,
            FromEmail = message.From?.EmailAddress?.Address,
            FromDisplayName = message.From?.EmailAddress?.Name,
            ReceivedUtc = message.ReceivedDateTime.HasValue
                ? message.ReceivedDateTime.Value.ToUnixTimeMilliseconds()
                : null,
            Classification = classification
        };
    }

    private static string MapClassification(MailboxMessageImportClassification classification)
    {
        return classification switch
        {
            MailboxMessageImportClassification.Task => "task",
            MailboxMessageImportClassification.Comment => "comment",
            _ => "reference-only"
        };
    }
}
