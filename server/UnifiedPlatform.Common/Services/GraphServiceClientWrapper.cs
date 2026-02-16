using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Graph.Users.Item.CheckMemberGroups;
using Microsoft.Graph.Users.Item.SendMail;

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
    Task PatchEventAsync(string userId, string eventId, Event eventData);
    Task SendEmailAsync(string userId, Message message);
    Task<DirectoryObject?> GetGroupMemberAsync(string groupId, string userId);
    Task<DirectoryObjectCollectionResponse?> GetUserMemberOfAsync(string userId);
    Task<DirectoryObjectCollectionResponse?> GetUserMemberOfNextPageAsync(string userId, string nextLink);
    Task<CheckMemberGroupsPostResponse?> CheckMemberGroupsAsync(string userId, CheckMemberGroupsPostRequestBody requestBody);
}

public class GraphServiceClientWrapper : IGraphServiceClientWrapper
{
    private readonly GraphServiceClient _graphClient;

    public GraphServiceClient Client => _graphClient;

    public GraphServiceClientWrapper(GraphServiceClient graphClient)
    {
        _graphClient = graphClient;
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
        return await _graphClient.Users[userId].CalendarView.GetAsync(requestConfiguration =>
        {
            requestConfiguration.QueryParameters.StartDateTime = startDateTime.ToString("o");
            requestConfiguration.QueryParameters.EndDateTime = endDateTime.ToString("o");
            requestConfiguration.Headers.Add("Prefer", "outlook.timezone=\"Eastern Standard Time\"");
            requestConfiguration.QueryParameters.Select = new[] { "subject", "body", "start", "end", "organizer", "location", "attendees", "showAs" };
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

    public async Task PatchEventAsync(string userId, string eventId, Event eventData)
    {
        await _graphClient.Users[userId].Events[eventId].PatchAsync(eventData);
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
}
