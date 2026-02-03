using System.Globalization;
using Azure.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Graph.Users.Item.CheckMemberGroups;
using Microsoft.Graph.Users.Item.SendMail;
using TimeZoneConverter;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Results;

namespace UnifiedPlatform.Common.Services
{
    public class GraphService : ICalendarService, IEmailService, IUserService
    {
        private class GraphServiceOptions
        {
            public required string AzureAppID { get; set; }
            public required string AzureClientSecret { get; set; }
            public required string AzureTenantID { get; set; }
        }

        private readonly GraphServiceClient? _graphClient;
        private readonly IGraphServiceClientWrapper? _graphClientWrapper;
        private readonly IMemoryCache _cache;
        private readonly IFileService _fileService;
        private readonly TimeSpan _cacheDuration = TimeSpan.FromMinutes(15);
        private const string GroupMembershipCachePrefix = "entra_group_member_";
        private const string UserIdCachePrefix = "entra_user_id_";
        private const string UserGroupMembershipsCachePrefix = "entra_user_memberships_";

        public GraphService(
            IConfigurationService configurationService,
            IMemoryCache cache,
            IFileService fileService,
            IGraphServiceClientWrapper? graphServiceClientWrapper = null
        )
        {
            _cache = cache;
            _fileService = fileService;

            if (graphServiceClientWrapper != null)
            {
                this._graphClientWrapper = graphServiceClientWrapper;
                this._graphClient = graphServiceClientWrapper.Client;
            }
            else
            {
                _graphClient = CreateGraphServiceClient(new GraphServiceOptions
                {
                    AzureAppID = configurationService.MicrosoftGraphAppId,
                    AzureClientSecret = configurationService.MicrosoftGraphClientSecret,
                    AzureTenantID = configurationService.MicrosoftGraphTenantId
                });
            }
        }

        private GraphServiceClient CreateGraphServiceClient(GraphServiceOptions options)
        {
            string[] scopes = new[] { "https://graph.microsoft.com/.default" };

            var clientSecretCredential = new ClientSecretCredential(
                options.AzureTenantID,
                options.AzureAppID,
                options.AzureClientSecret
            );

            return new GraphServiceClient(clientSecretCredential, scopes);
        }

        public async Task<string?> GetUserIdAsync(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Username cannot be null or empty.", nameof(username));

            string cacheKey = $"{UserIdCachePrefix}{username}";

            if (_cache.TryGetValue(cacheKey, out string? cachedId))
                return cachedId;

            UserCollectionResponse? matchingUsers = _graphClientWrapper != null
                ? await _graphClientWrapper.GetUsersAsync($"onPremisesSamAccountName eq '{username}'")
                : await _graphClient!.Users.GetAsync(requestConfiguration =>
                {
                    requestConfiguration.QueryParameters.Filter = $"onPremisesSamAccountName eq '{username}'";
                    requestConfiguration.QueryParameters.Select = ["id", "displayName", "userPrincipalName"];
                    requestConfiguration.QueryParameters.Count = true;
                    requestConfiguration.Headers.Add("ConsistencyLevel", "eventual");
                });

            if (matchingUsers == null || matchingUsers.Value == null || matchingUsers.Value.Count == 0)
                return null;

            string? userId = matchingUsers?.Value?.FirstOrDefault()?.Id;
            _cache.Set(cacheKey, userId, _cacheDuration);
            return userId;
        }

        public async Task<(string Email, string DisplayName)?> GetUserDetailsAsync(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Username cannot be null or empty.", nameof(username));

            var cacheKey = $"entra_user_details_{username}";

            if (_cache.TryGetValue(cacheKey, out (string Email, string DisplayName)? cachedDetails))
                return cachedDetails;

            UserCollectionResponse? matchingUsers = _graphClientWrapper != null
                ? await _graphClientWrapper.GetUsersAsync($"onPremisesSamAccountName eq '{username}'")
                : await _graphClient!.Users.GetAsync(requestConfiguration =>
                {
                    requestConfiguration.QueryParameters.Filter = $"onPremisesSamAccountName eq '{username}'";
                    requestConfiguration.QueryParameters.Select = new[] { "userPrincipalName", "displayName" };
                    requestConfiguration.QueryParameters.Count = true;
                    requestConfiguration.Headers.Add("ConsistencyLevel", "eventual");
                });

            if (matchingUsers == null || matchingUsers.Value == null || matchingUsers.Value.Count == 0)
                return null;

            var user = matchingUsers.Value.FirstOrDefault();
            if (user == null || string.IsNullOrEmpty(user.UserPrincipalName) || string.IsNullOrEmpty(user.DisplayName))
                return null;

            var result = (user.UserPrincipalName, user.DisplayName);
            _cache.Set(cacheKey, result, _cacheDuration);
            return result;
        }

        public async Task<bool> IsUserInGroupAsync(string userPrincipalName, Guid groupId)
        {
            if (string.IsNullOrWhiteSpace(userPrincipalName))
                throw new ArgumentException("User principal name cannot be null or empty.", nameof(userPrincipalName));

            string cacheKey = $"{GroupMembershipCachePrefix}{userPrincipalName}_{groupId:N}";

            if (_cache.TryGetValue(cacheKey, out bool cachedResult))
                return cachedResult;

            bool result = await CheckGroupMembershipAsync(userPrincipalName, groupId);

            _cache.Set(cacheKey, result, _cacheDuration);

            return result;
        }

        public async Task<List<Guid>> GetUserGroupMembershipsAsync(string userPrincipalName)
        {
            if (string.IsNullOrWhiteSpace(userPrincipalName))
                throw new ArgumentException("User principal name cannot be null or empty.", nameof(userPrincipalName));

            string cacheKey = $"{UserGroupMembershipsCachePrefix}{userPrincipalName}";

            if (_cache.TryGetValue(cacheKey, out List<Guid>? cachedGroups))
                return cachedGroups!;

            string? userId = await GetUserIdAsync(userPrincipalName);
            if (string.IsNullOrEmpty(userId))
                return [];

            var groupIds = new List<Guid>();
            var memberOfResponse = _graphClientWrapper != null
                ? await _graphClientWrapper.GetUserMemberOfAsync(userId)
                : await _graphClient!.Users[userId].MemberOf.GetAsync(requestConfiguration =>
                {
                    requestConfiguration.QueryParameters.Select = ["id"];
                });

            if (memberOfResponse == null)
                return groupIds;

            if (_graphClientWrapper != null)
            {
                if (memberOfResponse.Value != null)
                {
                    foreach (var member in memberOfResponse.Value)
                    {
                        if (Guid.TryParse(member.Id, out var groupId))
                        {
                            groupIds.Add(groupId);
                        }
                    }
                }
            }
            else
            {
                var pageIterator = PageIterator<DirectoryObject, DirectoryObjectCollectionResponse>.CreatePageIterator(
                    _graphClient!,
                    memberOfResponse,
                    (item) =>
                    {
                        if (item is Group group && Guid.TryParse(group.Id, out var groupId))
                        {
                            groupIds.Add(groupId);
                        }

                        return true;
                    }
                );

                await pageIterator.IterateAsync();
            }

            _cache.Set(cacheKey, groupIds, _cacheDuration);
            return groupIds;
        }

        private async Task<bool> CheckGroupMembershipAsync(string userPrincipalName, Guid groupId)
        {
            try
            {
                string? userId = await GetUserIdAsync(userPrincipalName);

                if (string.IsNullOrEmpty(userId))
                    return false;

                var requestBody = new CheckMemberGroupsPostRequestBody
                {
                    GroupIds = [groupId.ToString()]
                };

                var result = _graphClientWrapper != null
                    ? await _graphClientWrapper.CheckMemberGroupsAsync(userId, requestBody)
                    : await _graphClient!.Users[userId].CheckMemberGroups.PostAsCheckMemberGroupsPostResponseAsync(requestBody);

                return result?.Value?.Contains(groupId.ToString()) ?? false;
            }
            catch (Exception)
            {
                return false;
            }
        }


        #region Calendar
        private List<CalendarEvent> ToCalendarEvent(EventCollectionResponse events)
        {
            List<CalendarEvent> results = [];

            if (events.Value == null)
                return results;

            foreach (Event item in events.Value)
            {
                results.Add(new CalendarEvent
                {
                    Title = item.Subject ?? "",
                    StartDate = ConvertToDateTimeOffset(item.Start!),
                    EndDate = ConvertToDateTimeOffset(item.End!),
                    Location = item.Location?.DisplayName ?? "",
                    Description = item.Body?.Content ?? "",
                    Attendees = item.Attendees != null ? [.. item.Attendees.Select(x => x.EmailAddress?.Address ?? "")] : [],
                    ShowAs = CalendarEventShowAs.Busy
                });
            }

            return results;
        }

        private Event ToGraphEvent(CalendarEvent calendarEvent)
        {
            return new Event
            {
                Start = new DateTimeTimeZone
                {
                    DateTime = calendarEvent.StartDate.ToString("yyyy-MM-ddTHH:mm:ss.fff"),
                    TimeZone = "UTC"
                },
                End = new DateTimeTimeZone
                {
                    DateTime = calendarEvent.EndDate.ToString("yyyy-MM-ddTHH:mm:ss.fff"),
                    TimeZone = "UTC"
                },
                Body = new ItemBody
                {
                    Content = calendarEvent.Description,
                    ContentType = BodyType.Text
                },
                Subject = calendarEvent.Title,
                Attendees = calendarEvent.Attendees?.Select(email => new Attendee
                {
                    EmailAddress = new EmailAddress
                    {
                        Address = email
                    },
                    Type = AttendeeType.Required
                }).ToList(),
                Location = new Location
                {
                    DisplayName = calendarEvent.Location
                }
            };
        }

        public static DateTimeOffset ConvertToDateTimeOffset(DateTimeTimeZone graphDateTime)
        {
            if (graphDateTime == null || string.IsNullOrEmpty(graphDateTime.DateTime))
                throw new ArgumentNullException(nameof(graphDateTime));

            DateTime localDateTime = DateTime.Parse(graphDateTime.DateTime, CultureInfo.InvariantCulture, DateTimeStyles.None);

            string? tzId = graphDateTime.TimeZone;
            if (string.IsNullOrEmpty(tzId))
            { tzId = "UTC"; }

            try
            {
                TimeZoneInfo timeZoneInfo = TZConvert.GetTimeZoneInfo(tzId);
                TimeSpan offset = timeZoneInfo.GetUtcOffset(localDateTime);
                return new DateTimeOffset(localDateTime, offset);
            }
            catch
            {
                return new DateTimeOffset(localDateTime, TimeSpan.Zero);
            }
        }

        public async Task<IEnumerable<CalendarEvent>> GetCalendarEventsAsync(string username, DateTime start, DateTime end)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Username cannot be null or empty.", nameof(username));

            string? userId = await GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException($"UserId for '{username}' not found.");

            EventCollectionResponse? events = _graphClientWrapper != null
                ? await _graphClientWrapper.GetCalendarViewAsync(userId, start, end)
                : await _graphClient!.Users[userId].CalendarView.GetAsync(requestConfiguration =>
                {
                    requestConfiguration.QueryParameters.StartDateTime = start.ToString("o");
                    requestConfiguration.QueryParameters.EndDateTime = end.ToString("o");
                    requestConfiguration.Headers.Add("Prefer", "outlook.timezone=\"Eastern Standard Time\"");
                    requestConfiguration.QueryParameters.Select = ["subject", "body", "start", "end", "organizer", "location", "attendees"];
                });

            return ToCalendarEvent(events!);
        }

        /// <inheritdoc />
        public async Task<string> CreateEventAsync(string username, CalendarEvent calendarEvent)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Username cannot be null or empty.", nameof(username));

            if (calendarEvent == null)
                throw new ArgumentException("New event cannot be null or empty.", nameof(calendarEvent));

            string? userId = await GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException($"UserId for '{username}' not found.");

            Event newEvent = ToGraphEvent(calendarEvent);
            Event? newGraphEvent = _graphClientWrapper != null
                ? await _graphClientWrapper.CreateEventAsync(userId, newEvent)
                : await _graphClient!.Users[userId].Events.PostAsync(newEvent);

            if (string.IsNullOrWhiteSpace(newGraphEvent?.Id))
                throw new InvalidOperationException("Created event does not have an ID.");
            return newGraphEvent.Id;
        }

        /// <inheritdoc />
        public async Task UpdateEventAsync(string username, string eventId, CalendarEvent calendarEvent)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Username cannot be null or empty.", nameof(username));

            if (string.IsNullOrWhiteSpace(eventId))
                throw new ArgumentException("Event id not provided.", nameof(eventId));

            if (calendarEvent == null)
                throw new ArgumentException("Event not provided.", nameof(calendarEvent));

            string? userId = await GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException($"UserId for '{username}' not found.");

            Event updatedEvent = ToGraphEvent(calendarEvent);
            if (_graphClientWrapper != null)
            {
                await _graphClientWrapper.UpdateEventAsync(userId, eventId, updatedEvent);
            }
            else
            {
                await _graphClient!.Users[userId].Events[eventId].PatchAsync(updatedEvent);
            }
        }

        /// <inheritdoc />
        public async Task DeleteEventAsync(string username, string eventId)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Username cannot be null or empty.", nameof(username));

            if (string.IsNullOrWhiteSpace(eventId))
                throw new ArgumentException("Event id not provided.", nameof(eventId));

            string? userId = await GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException($"UserId for '{username}' not found.");

            if (_graphClientWrapper != null)
            {
                await _graphClientWrapper.DeleteEventAsync(userId, eventId);
            }
            else
            {
                await _graphClient!.Users[userId].Events[eventId].DeleteAsync();
            }
        }

        public async Task<Result> AddAttendeeToEventAsync(string username, string eventId, string attendeeEmail)
        {
            if (string.IsNullOrWhiteSpace(username))
                return Error.Validation("Username cannot be null or empty.");

            if (string.IsNullOrWhiteSpace(eventId))
                return Error.Validation("Event ID cannot be null or empty.");

            if (string.IsNullOrWhiteSpace(attendeeEmail))
                return Error.Validation("Attendee email cannot be null or empty.");

            string? userId = await GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                return Error.Validation($"UserId for '{username}' not found.");

            Event? existingEvent;
            try
            {
                existingEvent = _graphClientWrapper != null
                    ? await _graphClientWrapper.GetEventAsync(userId, eventId)
                    : await _graphClient!.Users[userId].Events[eventId].GetAsync(requestConfiguration =>
                    {
                        requestConfiguration.QueryParameters.Select = new[] { "attendees" };
                    });
            }
            catch (Microsoft.Graph.Models.ODataErrors.ODataError odataEx)
            {
                return new Error("GraphAPI", odataEx.Error?.Message ?? "An error occurred while accessing the calendar event");
            }
            catch (Exception ex)
            {
                return Error.Internal($"Failed to add attendee to calendar event: {ex.Message}");
            }

            if (existingEvent == null)
            {
                return Error.NotFound("Calendar Event", eventId);
            }

            var attendeesList = new List<Attendee>();

            if (existingEvent.Attendees != null)
            {
                attendeesList.AddRange(existingEvent.Attendees);
            }

            if (!attendeesList.Any(a => a.EmailAddress?.Address?.Equals(attendeeEmail, StringComparison.OrdinalIgnoreCase) ?? false))
            {
                attendeesList.Add(new Attendee
                {
                    EmailAddress = new EmailAddress
                    {
                        Address = attendeeEmail
                    },
                    Type = AttendeeType.Required
                });

                var updatedEvent = new Event
                {
                    Attendees = attendeesList
                };

                if (_graphClientWrapper != null)
                {
                    await _graphClientWrapper.PatchEventAsync(userId, eventId, updatedEvent);
                }
                else
                {
                    await _graphClient!.Users[userId].Events[eventId].PatchAsync(updatedEvent);
                }
            }
            return Result.Success();
        }

        public async Task UpdateEventShowAsToBusyAsync(string username, string eventId)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Username cannot be null or empty.", nameof(username));

            if (string.IsNullOrWhiteSpace(eventId))
                throw new ArgumentException("Event ID cannot be null or empty.", nameof(eventId));

            string? userId = await GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException($"UserId for '{username}' not found.");

            var updatedEvent = new Event
            {
                ShowAs = FreeBusyStatus.Busy
            };

            if (_graphClientWrapper != null)
            {
                await _graphClientWrapper.PatchEventAsync(userId, eventId, updatedEvent);
            }
            else
            {
                await _graphClient!.Users[userId].Events[eventId].PatchAsync(updatedEvent);
            }
        }

        #endregion Calendar

        #region Email
        public async Task SendEmailAsync(string username, Message message, List<string> recipients)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Username cannot be null or empty.", nameof(username));

            if (recipients == null || recipients.Count == 0)
                throw new ArgumentException("Recipients cannot be null or empty.", nameof(recipients));

            string? userId = await GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException($"UserId for '{username}' not found.");

            message.ToRecipients = [.. recipients.Select(email => new Recipient
            {
                EmailAddress = new EmailAddress
                {
                    Address = email
                }
            })];

            try
            {
                if (_graphClientWrapper != null)
                {
                    await _graphClientWrapper.SendEmailAsync(userId, message);
                }
                else
                {
                    await _graphClient!.Users[userId].SendMail.PostAsync(new SendMailPostRequestBody
                    {
                        Message = message,
                        SaveToSentItems = true
                    });
                }
            }
            catch (Exception ex)
            {
                // TODO: logging
                Console.WriteLine($"Error sending email", ex.Message);
                throw;
            }
        }

        public async Task SendEmailAsync(
            string sender,
            string subject,
            string body,
            List<string> recipients,
            bool isHtml,
            List<FileAttachmentViewModel>? attachments = null)
        {
            var message = new Message
            {
                Subject = subject,
                Body = new ItemBody
                {
                    Content = body,
                    ContentType = isHtml ? BodyType.Html : BodyType.Text
                }
            };

            if (attachments?.Count > 0)
            {
                // Note: Using a generic container name for notification attachments. 
                // In a real scenario, this might be configurable.
                await _fileService.AttachFilesToEmailAsync("notifications", message, attachments);
            }

            await SendEmailAsync(sender, message, recipients);
        }
        #endregion Email
    }
}
