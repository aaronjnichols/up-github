using UnifiedPlatform.Common.Models;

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
        public Task AddAttendeeToEventAsync(string username, string eventId, string attendeeEmail);
        public Task UpdateEventShowAsToBusyAsync(string username, string eventId);
    }
}
