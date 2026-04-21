using Microsoft.Extensions.Logging;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Graph.Users.Item.CheckMemberGroups;
using Microsoft.Graph.Users.Item.SendMail;
using InboxDeltaGetResponse = Microsoft.Graph.Users.Item.MailFolders.Item.Messages.Delta.DeltaGetResponse;

namespace UnifiedPlatform.Common.Services;

public interface IGraphServiceClientWrapper
{
    GraphServiceClient Client { get; }
    Task<UserCollectionResponse?> GetUsersAsync(string filter);
    Task<EventCollectionResponse?> GetCalendarViewAsync(string userId, DateTime startDateTime, DateTime endDateTime);
    Task<Event?> CreateEventAsync(string userId, Event eventData);
    Task UpdateEventAsync(string userId, string eventId, Event eventData);
    Task DeleteEventAsync(string userId, string eventId);
    Task<Event?> GetEventAsync(string userId, string eventId);
    Task<MailboxSettings?> GetMailboxSettingsAsync(string userId);
    Task<bool> IsSharedMailboxAsync(string userId);
    Task<string> ResolveCurrentUserTimeZoneIdAsync(string? userId, string fallbackTimeZoneId = "Eastern Standard Time");
    Task<string> ResolveCurrentUserTimeZoneIdByUsernameAsync(string? username, string fallbackTimeZoneId = "Eastern Standard Time");
    Task PatchEventAsync(string userId, string eventId, Event eventData);
    Task<List<Message>> GetMailboxMessagesAsync(
        string mailboxUserId,
        long? receivedFromUtc = null,
        bool newestFirst = true,
        int? top = null,
        bool includeBody = false);
    Task<(List<Message> Messages, string? NextLink)> GetMailboxMessagesPageAsync(
        string mailboxUserId,
        long? receivedFromUtc = null,
        bool newestFirst = true,
        int? top = null,
        bool includeBody = false,
        string? nextLink = null);
    Task<(List<Message> Messages, string? DeltaLink)> InitializeMailboxMessagesDeltaAsync(
        string mailboxUserId,
        long? receivedFromUtc = null);
    Task<(List<Message> Messages, string? DeltaLink)> GetMailboxMessagesDeltaAsync(string mailboxUserId, string? deltaLink);
    Task<List<Attachment>> GetMessageAttachmentsAsync(string mailboxUserId, string messageId);
    Task DeleteMailboxMessageAsync(string mailboxUserId, string messageId);
    Task<List<(string Id, string DisplayName, string Mail)>> SearchSharedMailboxesAsync(string searchTerm);
    Task SendEmailAsync(string userId, Message message);
    Task<DirectoryObject?> GetGroupMemberAsync(string groupId, string userId);
    Task<DirectoryObjectCollectionResponse?> GetUserMemberOfAsync(string userId);
    Task<DirectoryObjectCollectionResponse?> GetUserMemberOfNextPageAsync(string userId, string nextLink);
    Task<CheckMemberGroupsPostResponse?> CheckMemberGroupsAsync(string userId, CheckMemberGroupsPostRequestBody requestBody);
}

public class GraphServiceClientWrapper : IGraphServiceClientWrapper
{
    private const string InboxFolderId = "Inbox";
    private readonly GraphServiceClient _graphClient;
    private readonly ILogger<GraphServiceClientWrapper> _logger;

    public GraphServiceClient Client => _graphClient;

    public GraphServiceClientWrapper(
        GraphServiceClient graphClient,
        ILogger<GraphServiceClientWrapper> logger)
    {
        _graphClient = graphClient;
        _logger = logger;
    }

    public async Task<UserCollectionResponse?> GetUsersAsync(string filter)
    {
        return await _graphClient.Users.GetAsync(requestConfiguration =>
        {
            requestConfiguration.QueryParameters.Filter = filter;
            requestConfiguration.QueryParameters.Select = new[] { "id", "displayName", "userPrincipalName" };
            requestConfiguration.QueryParameters.Count = true;
            requestConfiguration.Headers.Add("ConsistencyLevel", "eventual");
        });
    }

    public async Task<EventCollectionResponse?> GetCalendarViewAsync(string userId, DateTime startDateTime, DateTime endDateTime)
    {
        var userTimeZone = await ResolveCurrentUserTimeZoneIdAsync(userId, "Eastern Standard Time");

        return await _graphClient.Users[userId].CalendarView.GetAsync(requestConfiguration =>
        {
            requestConfiguration.QueryParameters.StartDateTime = startDateTime.ToString("o");
            requestConfiguration.QueryParameters.EndDateTime = endDateTime.ToString("o");
            requestConfiguration.Headers.Add("Prefer", $"outlook.timezone=\"{userTimeZone}\"");
            requestConfiguration.QueryParameters.Select = new[] { "subject", "body", "start", "end", "organizer", "location", "attendees", "showAs", "isAllDay" };
        });
    }

    public async Task<Event?> CreateEventAsync(string userId, Event eventData)
    {
        return await _graphClient.Users[userId].Events.PostAsync(eventData);
    }

    public async Task UpdateEventAsync(string userId, string eventId, Event eventData)
    {
        await _graphClient.Users[userId].Events[eventId].PatchAsync(eventData);
    }

    public async Task DeleteEventAsync(string userId, string eventId)
    {
        await _graphClient.Users[userId].Events[eventId].DeleteAsync();
    }

    public async Task<Event?> GetEventAsync(string userId, string eventId)
    {
        return await _graphClient.Users[userId].Events[eventId].GetAsync(requestConfiguration =>
        {
            requestConfiguration.QueryParameters.Select = new[] { "attendees" };
        });
    }

    public async Task<MailboxSettings?> GetMailboxSettingsAsync(string userId)
    {
        return await _graphClient.Users[userId].MailboxSettings.GetAsync(requestConfiguration =>
        {
            requestConfiguration.QueryParameters.Select = ["timeZone", "userPurpose"];
        });
    }

    public async Task<bool> IsSharedMailboxAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        try
        {
            var mailboxSettings = await GetMailboxSettingsAsync(userId);
            return mailboxSettings?.UserPurpose == UserPurpose.Shared;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to verify shared mailbox status for Graph user {UserId}.",
                userId);
            return false;
        }
    }

    public async Task<string> ResolveCurrentUserTimeZoneIdAsync(string? userId, string fallbackTimeZoneId = "Eastern Standard Time")
    {
        if (string.IsNullOrWhiteSpace(userId))
            return fallbackTimeZoneId;

        try
        {
            var mailboxSettings = await GetMailboxSettingsAsync(userId);
            if (!string.IsNullOrWhiteSpace(mailboxSettings?.TimeZone))
                return mailboxSettings.TimeZone;
        }
        catch
        {
        }

        return fallbackTimeZoneId;
    }

    public async Task<string> ResolveCurrentUserTimeZoneIdByUsernameAsync(string? username, string fallbackTimeZoneId = "Eastern Standard Time")
    {
        if (string.IsNullOrWhiteSpace(username))
            return fallbackTimeZoneId;

        try
        {
            var sanitizedValue = username.Replace("'", "''");
            var filter = $"onPremisesSamAccountName eq '{sanitizedValue}' or mail eq '{sanitizedValue}' or userPrincipalName eq '{sanitizedValue}'";
            var matchingUsers = await GetUsersAsync(filter);
            var userId = matchingUsers?.Value?.FirstOrDefault()?.Id;

            return await ResolveCurrentUserTimeZoneIdAsync(userId, fallbackTimeZoneId);
        }
        catch
        {
            return fallbackTimeZoneId;
        }
    }

    public async Task PatchEventAsync(string userId, string eventId, Event eventData)
    {
        await _graphClient.Users[userId].Events[eventId].PatchAsync(eventData);
    }

    public async Task<List<Message>> GetMailboxMessagesAsync(
        string mailboxUserId,
        long? receivedFromUtc = null,
        bool newestFirst = true,
        int? top = null,
        bool includeBody = false)
    {
        var messages = new List<Message>();
        var remaining = top;
        var response = await _graphClient.Users[mailboxUserId].MailFolders[InboxFolderId].Messages.GetAsync(config =>
        {
            config.QueryParameters.Select = includeBody
                ?
                [
                    "id",
                    "subject",
                    "body",
                    "from",
                    "receivedDateTime",
                    "conversationId",
                    "internetMessageId",
                    "hasAttachments"
                ]
                :
                [
                    "id",
                    "subject",
                    "from",
                    "receivedDateTime",
                    "conversationId",
                    "internetMessageId"
                ];
            config.QueryParameters.Orderby = [$"receivedDateTime {(newestFirst ? "desc" : "asc")}"];
            if (receivedFromUtc.HasValue)
            {
                config.QueryParameters.Filter =
                    $"receivedDateTime ge {DateTimeOffset.FromUnixTimeMilliseconds(receivedFromUtc.Value).UtcDateTime:O}";
            }

            if (remaining.HasValue)
            {
                config.QueryParameters.Top = Math.Min(remaining.Value, 50);
            }
        });

        while (response != null)
        {
            if (response.Value is { Count: > 0 })
            {
                if (remaining.HasValue)
                {
                    var nextBatch = response.Value.Take(remaining.Value).ToList();
                    messages.AddRange(nextBatch);
                    remaining -= nextBatch.Count;
                    if (remaining <= 0)
                    {
                        break;
                    }
                }
                else
                {
                    messages.AddRange(response.Value);
                }
            }

            if (string.IsNullOrWhiteSpace(response.OdataNextLink))
            {
                break;
            }

            response = await _graphClient.Users[mailboxUserId]
                .MailFolders[InboxFolderId]
                .Messages
                .WithUrl(response.OdataNextLink)
                .GetAsync();
        }

        return messages;
    }

    public async Task<(List<Message> Messages, string? NextLink)> GetMailboxMessagesPageAsync(
        string mailboxUserId,
        long? receivedFromUtc = null,
        bool newestFirst = true,
        int? top = null,
        bool includeBody = false,
        string? nextLink = null)
    {
        var response = string.IsNullOrWhiteSpace(nextLink)
            ? await _graphClient.Users[mailboxUserId].MailFolders[InboxFolderId].Messages.GetAsync(config =>
            {
                config.QueryParameters.Select = includeBody
                    ?
                    [
                        "id",
                        "subject",
                        "body",
                        "from",
                        "receivedDateTime",
                        "conversationId",
                        "internetMessageId",
                        "hasAttachments"
                    ]
                    :
                    [
                        "id",
                        "subject",
                        "from",
                        "receivedDateTime",
                        "conversationId",
                        "internetMessageId"
                    ];
                config.QueryParameters.Orderby = [$"receivedDateTime {(newestFirst ? "desc" : "asc")}"];
                if (receivedFromUtc.HasValue)
                {
                    config.QueryParameters.Filter =
                        $"receivedDateTime ge {DateTimeOffset.FromUnixTimeMilliseconds(receivedFromUtc.Value).UtcDateTime:O}";
                }

                if (top.HasValue)
                {
                    config.QueryParameters.Top = Math.Min(top.Value, 50);
                }
            })
            : await _graphClient.Users[mailboxUserId]
                .MailFolders[InboxFolderId]
                .Messages
                .WithUrl(nextLink)
                .GetAsync();

        return (response?.Value?.ToList() ?? [], response?.OdataNextLink);
    }

    public async Task<(List<Message> Messages, string? DeltaLink)> GetMailboxMessagesDeltaAsync(string mailboxUserId, string? deltaLink)
    {
        if (!string.IsNullOrWhiteSpace(deltaLink))
        {
            var deltaResponse = await _graphClient.Users[mailboxUserId]
                .MailFolders[InboxFolderId]
                .Messages
                .Delta
                .WithUrl(deltaLink)
                .GetAsDeltaGetResponseAsync();

            if (deltaResponse == null)
            {
                return ([], null);
            }

            return await ReadDeltaMessagesAsync(deltaResponse);
        }

        return await InitializeMailboxMessagesDeltaAsync(mailboxUserId);
    }

    public async Task<(List<Message> Messages, string? DeltaLink)> InitializeMailboxMessagesDeltaAsync(
        string mailboxUserId,
        long? receivedFromUtc = null)
    {
        var initialResponse = await _graphClient.Users[mailboxUserId].MailFolders[InboxFolderId].Messages.Delta.GetAsDeltaGetResponseAsync(config =>
        {
            config.QueryParameters.Select =
            [
                "id",
                "subject",
                "body",
                "from",
                "receivedDateTime",
                "conversationId",
                "internetMessageId",
                "hasAttachments"
            ];

            if (receivedFromUtc.HasValue)
            {
                config.QueryParameters.Filter =
                    $"receivedDateTime ge {DateTimeOffset.FromUnixTimeMilliseconds(receivedFromUtc.Value).UtcDateTime:O}";
            }
        });

        if (initialResponse == null)
        {
            return ([], null);
        }

        return await ReadDeltaMessagesAsync(initialResponse);
    }

    public async Task<List<Attachment>> GetMessageAttachmentsAsync(string mailboxUserId, string messageId)
    {
        var attachments = new List<Attachment>();
        var response = await _graphClient.Users[mailboxUserId]
            .Messages[messageId]
            .Attachments
            .GetAsync();

        while (response != null)
        {
            if (response.Value != null)
            {
                attachments.AddRange(response.Value);
            }

            if (string.IsNullOrWhiteSpace(response.OdataNextLink))
            {
                break;
            }

            response = await _graphClient.Users[mailboxUserId]
                .Messages[messageId]
                .Attachments
                .WithUrl(response.OdataNextLink)
                .GetAsync();
        }

        return attachments;
    }

    public async Task DeleteMailboxMessageAsync(string mailboxUserId, string messageId)
    {
        await _graphClient.Users[mailboxUserId]
            .Messages[messageId]
            .DeleteAsync();
    }

    public async Task<List<(string Id, string DisplayName, string Mail)>> SearchSharedMailboxesAsync(string searchTerm)
    {
        var sanitizedSearchTerm = searchTerm.Replace("'", "''");
        var response = await _graphClient.Users.GetAsync(config =>
        {
            config.QueryParameters.Filter =
                $"startsWith(displayName,'{sanitizedSearchTerm}') or startsWith(mail,'{sanitizedSearchTerm}') or startsWith(userPrincipalName,'{sanitizedSearchTerm}')";
            config.QueryParameters.Select = ["id", "displayName", "mail", "userPrincipalName"];
            config.QueryParameters.Top = 20;
            config.QueryParameters.Count = true;
            config.Headers.Add("ConsistencyLevel", "eventual");
        });

        var candidateUsers = response?.Value?
            .Where(user =>
                !string.IsNullOrWhiteSpace(user.Id)
                && (!string.IsNullOrWhiteSpace(user.Mail) || !string.IsNullOrWhiteSpace(user.UserPrincipalName)))
            .ToList() ?? [];

        var sharedMailboxChecks = await Task.WhenAll(candidateUsers.Select(async user => new
        {
            User = user,
            IsSharedMailbox = await IsSharedMailboxAsync(user.Id!)
        }));

        if (candidateUsers.Count > 0 && sharedMailboxChecks.All(result => !result.IsSharedMailbox))
        {
            _logger.LogInformation(
                "Shared mailbox search for '{SearchTerm}' returned {CandidateCount} Graph user matches, but none could be verified as shared mailboxes.",
                searchTerm,
                candidateUsers.Count);
        }

        return sharedMailboxChecks
            .Where(result => result.IsSharedMailbox)
            .Select(result => (
                result.User.Id!,
                result.User.DisplayName ?? result.User.Mail ?? result.User.UserPrincipalName!,
                result.User.Mail ?? result.User.UserPrincipalName!))
            .ToList();
    }

    public async Task SendEmailAsync(string userId, Message message)
    {
        await _graphClient.Users[userId].SendMail.PostAsync(new SendMailPostRequestBody
        {
            Message = message,
            SaveToSentItems = true
        });
    }

    public async Task<DirectoryObject?> GetGroupMemberAsync(string groupId, string userId)
    {
        try
        {
            var members = await _graphClient.Groups[groupId].Members.GetAsync();
            return members?.Value?.FirstOrDefault(m => m.Id == userId);
        }
        catch
        {
            return null;
        }
    }

    public async Task<DirectoryObjectCollectionResponse?> GetUserMemberOfAsync(string userId)
    {
        return await _graphClient.Users[userId].MemberOf.GetAsync();
    }

    public async Task<DirectoryObjectCollectionResponse?> GetUserMemberOfNextPageAsync(string userId, string nextLink)
    {
        return await _graphClient.Users[userId].MemberOf
            .WithUrl(nextLink)
            .GetAsync();
    }

    public async Task<CheckMemberGroupsPostResponse?> CheckMemberGroupsAsync(string userId, CheckMemberGroupsPostRequestBody requestBody)
    {
        return await _graphClient.Users[userId].CheckMemberGroups.PostAsCheckMemberGroupsPostResponseAsync(requestBody);
    }

    private async Task<(List<Message> Messages, string? DeltaLink)> ReadDeltaMessagesAsync(InboxDeltaGetResponse response)
    {
        var messages = new List<Message>();
        var pageIterator = PageIterator<Message, InboxDeltaGetResponse>.CreatePageIterator(
            _graphClient,
            response,
            message =>
            {
                messages.Add(message);
                return true;
            });

        await pageIterator.IterateAsync();

        return (messages, pageIterator.Deltalink ?? response.OdataDeltaLink);
    }
}
