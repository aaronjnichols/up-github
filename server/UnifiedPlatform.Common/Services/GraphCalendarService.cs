using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Graph.Models;
using Microsoft.Graph.Models.ODataErrors;
using TimeZoneConverter;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Results;

namespace UnifiedPlatform.Common.Services
{
    public class GraphCalendarService : ICalendarService
    {
        private readonly IUserService _userService;
        private readonly IGraphServiceClientWrapper _graphClientWrapper;
        private readonly ILogger<GraphCalendarService> _logger;

        public GraphCalendarService(
            IUserService userService,
            IGraphServiceClientWrapper graphServiceClientWrapper,
            ILogger<GraphCalendarService> logger
        )
        {
            _userService = userService;
            _graphClientWrapper = graphServiceClientWrapper;
            _logger = logger;
        }

        private static CalendarEventShowAs MapShowAs(FreeBusyStatus? status)
        {
            return status switch
            {
                FreeBusyStatus.Free => CalendarEventShowAs.Free,
                FreeBusyStatus.Tentative => CalendarEventShowAs.Tentative,
                FreeBusyStatus.Busy => CalendarEventShowAs.Busy,
                FreeBusyStatus.Oof => CalendarEventShowAs.OutOfOffice,
                FreeBusyStatus.WorkingElsewhere => CalendarEventShowAs.Busy,
                FreeBusyStatus.Unknown => CalendarEventShowAs.Busy,
                _ => CalendarEventShowAs.Busy
            };
        }

        private static FreeBusyStatus MapToFreeBusyStatus(CalendarEventShowAs showAs)
        {
            return showAs switch
            {
                CalendarEventShowAs.Free => FreeBusyStatus.Free,
                CalendarEventShowAs.Tentative => FreeBusyStatus.Tentative,
                CalendarEventShowAs.Busy => FreeBusyStatus.Busy,
                CalendarEventShowAs.OutOfOffice => FreeBusyStatus.Oof,
                _ => FreeBusyStatus.Busy
            };
        }

        private static List<CalendarEvent> ToCalendarEvent(EventCollectionResponse events)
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
                    IsAllDay = item.IsAllDay ?? false,
                    Location = item.Location?.DisplayName ?? "",
                    Description = item.Body?.Content ?? "",
                    Attendees = item.Attendees != null ? [.. item.Attendees.Select(x => x.EmailAddress?.Address ?? "")] : [],
                    ShowAs = MapShowAs(item.ShowAs)
                });
            }

            return results;
        }

        private static Event ToGraphEvent(CalendarEvent calendarEvent, string userTimeZone)
        {
            bool isAllDay = calendarEvent.IsAllDay;
            var normalizedTimeZone = string.IsNullOrWhiteSpace(userTimeZone) ? "UTC" : userTimeZone;
            DateTimeOffset userStart = calendarEvent.StartDate;

            try
            {
                var timeZoneInfo = TZConvert.GetTimeZoneInfo(normalizedTimeZone);
                userStart = TimeZoneInfo.ConvertTime(calendarEvent.StartDate, timeZoneInfo);
            }
            catch
            {
                normalizedTimeZone = "UTC";
                userStart = calendarEvent.StartDate.ToUniversalTime();
            }

            var localStart = userStart.Date;

            return new Event
            {
                IsAllDay = isAllDay,
                Start = new DateTimeTimeZone
                {
                    DateTime = isAllDay ? localStart.ToString("yyyy-MM-ddT00:00:00.000") : calendarEvent.StartDate.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss.fff"),
                    TimeZone = isAllDay ? normalizedTimeZone : "UTC"
                },
                End = new DateTimeTimeZone
                {
                    DateTime = isAllDay ? localStart.AddDays(1).ToString("yyyy-MM-ddT00:00:00.000") : calendarEvent.EndDate.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss.fff"),
                    TimeZone = isAllDay ? normalizedTimeZone : "UTC"
                },
                Body = new ItemBody
                {
                    Content = calendarEvent.Description,
                    ContentType = BodyType.Text
                },
                Subject = calendarEvent.Title,
                ShowAs = MapToFreeBusyStatus(calendarEvent.ShowAs),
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

            string? userId = await _userService.GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException($"UserId for '{username}' not found.");

            EventCollectionResponse? events = await _graphClientWrapper.GetCalendarViewAsync(userId, start, end);

            if (events == null)
                return Enumerable.Empty<CalendarEvent>();

            return ToCalendarEvent(events);
        }

        /// <inheritdoc />
        public async Task<string> CreateEventAsync(string username, CalendarEvent calendarEvent)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Username cannot be null or empty.", nameof(username));

            if (calendarEvent == null)
                throw new ArgumentException("New event cannot be null or empty.", nameof(calendarEvent));

            string? userId = await _userService.GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException($"UserId for '{username}' not found.");

            var timeZoneId = await _graphClientWrapper.ResolveCurrentUserTimeZoneIdAsync(userId, "UTC");
            Event newEvent = ToGraphEvent(calendarEvent, timeZoneId);
            Event? newGraphEvent = await _graphClientWrapper.CreateEventAsync(userId, newEvent);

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

            string? userId = await _userService.GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException($"UserId for '{username}' not found.");

            var timeZoneId = await _graphClientWrapper.ResolveCurrentUserTimeZoneIdAsync(userId, "UTC");
            Event updatedEvent = ToGraphEvent(calendarEvent, timeZoneId);
            await _graphClientWrapper.UpdateEventAsync(userId, eventId, updatedEvent);
        }

        /// <inheritdoc />
        public async Task DeleteEventAsync(string username, string eventId)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Username cannot be null or empty.", nameof(username));

            if (string.IsNullOrWhiteSpace(eventId))
                throw new ArgumentException("Event id not provided.", nameof(eventId));

            string? userId = await _userService.GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException($"UserId for '{username}' not found.");

            await _graphClientWrapper.DeleteEventAsync(userId, eventId);
        }

        public async Task<Result> AddAttendeeToEventAsync(string username, string eventId, string attendeeEmail)
        {
            if (string.IsNullOrWhiteSpace(username))
                return Error.Validation("Username cannot be null or empty.");

            if (string.IsNullOrWhiteSpace(eventId))
                return Error.Validation("Event ID cannot be null or empty.");

            if (string.IsNullOrWhiteSpace(attendeeEmail))
                return Error.Validation("Attendee email cannot be null or empty.");

            string? userId = await _userService.GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                return Error.Validation($"UserId for '{username}' not found.");

            Event? existingEvent;
            try
            {
                existingEvent = await _graphClientWrapper.GetEventAsync(userId, eventId);
            }
            catch (ODataError odataEx)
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

                await _graphClientWrapper.PatchEventAsync(userId, eventId, updatedEvent);
            }
            return Result.Success();
        }

        public async Task UpdateEventShowAsToBusyAsync(string username, string eventId)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Username cannot be null or empty.", nameof(username));

            if (string.IsNullOrWhiteSpace(eventId))
                throw new ArgumentException("Event ID cannot be null or empty.", nameof(eventId));

            string? userId = await _userService.GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException($"UserId for '{username}' not found.");

            var updatedEvent = new Event
            {
                ShowAs = FreeBusyStatus.Busy
            };

            await _graphClientWrapper.PatchEventAsync(userId, eventId, updatedEvent);
        }
    }
}
