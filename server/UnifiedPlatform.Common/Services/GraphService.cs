using System.Globalization;
using Azure.Identity;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Graph.Users.Item.SendMail;
using TimeZoneConverter;
using UnifiedPlatform.Common.Models;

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

        private readonly GraphServiceClient _graphClient;

        public GraphService(IConfigurationService configurationService)
        {
            this._graphClient = CreateGraphServiceClient(new GraphServiceOptions
            {
                AzureAppID = configurationService.MicrosoftGraphAppId,
                AzureClientSecret = configurationService.MicrosoftGraphClientSecret,
                AzureTenantID = configurationService.MicrosoftGraphTenantId
            });
        }

        private GraphServiceClient CreateGraphServiceClient(GraphServiceOptions options)
        {
            var scopes = new[] { "https://graph.microsoft.com/.default" };

            var clientSecretCredential = new ClientSecretCredential(
                options.AzureTenantID,
                options.AzureAppID,
                options.AzureClientSecret
            );

            return new GraphServiceClient(clientSecretCredential, scopes);
        }

        public async Task<string?> GetUserIdAsync(string username)
        {
            UserCollectionResponse? matchingUsers = await _graphClient.Users.GetAsync(requestConfiguration =>
            {
                requestConfiguration.QueryParameters.Filter = $"onPremisesSamAccountName eq '{username}'";
                requestConfiguration.QueryParameters.Select = new[] { "id", "displayName", "userPrincipalName" };
                requestConfiguration.QueryParameters.Count = true;
                requestConfiguration.Headers.Add("ConsistencyLevel", "eventual");
            });

            return matchingUsers?.Value?.FirstOrDefault()?.Id;
        }

        #region Calendar
        private List<CalendarEvent> ToCalendarEvent(EventCollectionResponse events)
        {
            List<CalendarEvent> results = new();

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
                    Attendees = item.Attendees != null ? item.Attendees.Select(x => x.EmailAddress?.Address ?? "").ToList() : new List<string>(),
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
                    DateTime = calendarEvent.StartDate.ToString("o"),
                    TimeZone = "UTC"
                },
                End = new DateTimeTimeZone
                {
                    DateTime = calendarEvent.EndDate.ToString("o"),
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
                throw new ArgumentException("TimeZone is missing in DateTimeTimeZone.");

            TimeZoneInfo timeZoneInfo = TZConvert.GetTimeZoneInfo(tzId);

            TimeSpan offset = timeZoneInfo.GetUtcOffset(localDateTime);
            return new DateTimeOffset(localDateTime, offset);
        }

        public async Task<IEnumerable<CalendarEvent>> GetCalendarEventsAsync(string username, DateTime start, DateTime end)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Username cannot be null or empty.", nameof(username));

            string? userId = await GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException($"UserId for '{username}' not found.");

            EventCollectionResponse? events = await _graphClient.Users[userId].CalendarView
                .GetAsync(requestConfiguration =>
                {
                    requestConfiguration.QueryParameters.StartDateTime = start.ToString("o");
                    requestConfiguration.QueryParameters.EndDateTime = end.ToString("o");
                    requestConfiguration.QueryParameters.Select = new[] { "subject", "body", "start", "end", "organizer", "location", "attendees" };
                });

            return ToCalendarEvent(events!);
        }

        /// <inheritdoc />
        public async Task<string> CreateEventAsync(string username, CalendarEvent calendarEvent)
        {
            string? userId = await GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException($"UserId for '{username}' not found.");

            if (calendarEvent == null)
                throw new ArgumentException("New event cannot be null or empty.", "calendarEvent");

            Event newEvent = ToGraphEvent(calendarEvent);
            Event? newGraphEvent = await _graphClient.Users[userId].Events.PostAsync(newEvent);

            if (string.IsNullOrWhiteSpace(newGraphEvent?.Id))
                throw new InvalidOperationException("Created event does not have an ID.");
            return newGraphEvent.Id;
        }

        /// <inheritdoc />
        public async Task UpdateEventAsync(string username, string eventId, CalendarEvent calendarEvent)
        {
            string? userId = await GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException($"UserId for '{username}' not found.");

            if (string.IsNullOrWhiteSpace(eventId))
            { throw new ArgumentException("Event id not provided.", "eventId"); }

            if (calendarEvent == null)
            { throw new ArgumentException("Event not provided.", "updatedEvent"); }

            Event updatedEvent = ToGraphEvent(calendarEvent);
            await _graphClient.Users[userId].Events[eventId].PatchAsync(updatedEvent);
        }

        /// <inheritdoc />
        public async Task DeleteEventAsync(string username, string eventId)
        {
            string? userId = await GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException($"UserId for '{username}' not found.");

            if (string.IsNullOrWhiteSpace(eventId))
            { throw new ArgumentException("Event id not provided.", "eventId"); }

            await _graphClient.Users[userId].Events[eventId].DeleteAsync();
        }

        public async Task AddAttendeeToEventAsync(string username, string eventId, string attendeeEmail)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Username cannot be null or empty.", nameof(username));

            if (string.IsNullOrWhiteSpace(eventId))
                throw new ArgumentException("Event ID cannot be null or empty.", nameof(eventId));

            if (string.IsNullOrWhiteSpace(attendeeEmail))
                throw new ArgumentException("Attendee email cannot be null or empty.", nameof(attendeeEmail));

            string? userId = await GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException($"UserId for '{username}' not found.");

            Event? existingEvent = await _graphClient.Users[userId].Events[eventId].GetAsync(requestConfiguration =>
            {
                requestConfiguration.QueryParameters.Select = new[] { "attendees" };
            });

            if (existingEvent == null)
                throw new InvalidOperationException($"Event with ID '{eventId}' not found.");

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
            }

            var updatedEvent = new Event
            {
                Attendees = attendeesList
            };

            await _graphClient.Users[userId].Events[eventId].PatchAsync(updatedEvent);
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

            await _graphClient.Users[userId].Events[eventId].PatchAsync(updatedEvent);
        }

        #endregion Calendar

        #region Email
        public async Task SendEmailAsync(string username, Message message, List<string> recipients)
        {
            string? userId = await GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException($"UserId for '{username}' not found.");

            if (recipients == null || recipients.Count == 0)
                throw new ArgumentException("Recipients cannot be null or empty.", nameof(recipients));

            message.ToRecipients = recipients.Select(email => new Recipient
            {
                EmailAddress = new EmailAddress
                {
                    Address = email
                }
            }).ToList();

            try
            {
                await _graphClient.Users[userId].SendMail.PostAsync(new SendMailPostRequestBody
                {
                    Message = message,
                    SaveToSentItems = true
                });
            }
            catch (Exception ex)
            {
                // TODO: logging
                Console.WriteLine($"Error sending email", ex.Message);
            }
        }
        #endregion Email
    }
}
