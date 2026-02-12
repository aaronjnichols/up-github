using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Results;

namespace UnifiedPlatform.Common.Services
{
    public interface ICalendarService
    {
        /// <summary>
        /// Retrieve calendar events within a date range for a user
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="start"></param>
        /// <param name="end"></param>
        /// <returns></returns>
        public Task<IEnumerable<CalendarEvent>> GetCalendarEventsAsync(string username, DateTime start, DateTime end);

        /// <summary>
        /// Create a new calendar event for a user
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="newEvent"></param>
        /// <returns></returns>
        public Task<string> CreateEventAsync(string username, CalendarEvent newEvent);

        /// <summary>
        /// Update an existing calendar event
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="eventId"></param>
        /// <param name="updatedEvent"></param>
        /// <returns></returns>
        public Task UpdateEventAsync(string username, string eventId, CalendarEvent updatedEvent);

        /// <summary>
        /// Delete a calendar event
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="eventId"></param>
        /// <returns></returns>
        public Task DeleteEventAsync(string username, string eventId);

        /// <summary>
        /// Add the current user as an attendee to an existing calendar event
        /// </summary>
        /// <param name="username">The username of the calendar owner</param>
        /// <param name="eventId">The ID of the event to update</param>
        /// <param name="attendeeEmail">The email address of the attendee to add</param>
        /// <returns>Result indicating success or failure with error details</returns>
        public Task<Result> AddAttendeeToEventAsync(string username, string eventId, string attendeeEmail);

        public Task UpdateEventShowAsToBusyAsync(string username, string eventId);
    }
}
