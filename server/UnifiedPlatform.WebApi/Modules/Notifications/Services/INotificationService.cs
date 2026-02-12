using UnifiedPlatform.WebApi.Modules.Notifications.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Notifications.Services
{
    /// <summary>
    /// Service interface for managing notifications.
    /// Provides methods for retrieving pending notifications, marking notifications as read, and querying notifications by date range.
    /// </summary>
    public interface INotificationService
    {
        /// <summary>
        /// Retrieves all pending in-app notifications for a specific user and marks them as sent.
        /// </summary>
        /// <param name="username">The username of the user to retrieve notifications for.</param>
        /// <returns>A list of <see cref="InAppNotificationViewModel"/> objects containing pending notifications for the user.</returns>
        Task<List<InAppNotificationViewModel>> GetPendingInAppNotificationsAsync(string username);

        /// <summary>
        /// Gets the count of unread in-app notifications for a user.
        /// </summary>
        /// <param name="username">The username of the user.</param>
        /// <returns>The count of unread notifications.</returns>
        Task<int> GetUnreadInAppNotificationCountAsync(string username);

        /// <summary>
        /// Marks a specific notification as read for a user.
        /// </summary>
        /// <param name="notificationId">The unique identifier of the notification to mark as read.</param>
        /// <param name="username">The username of the user who is reading the notification.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        Task MarkAsReadAsync(int notificationId, string username);

        /// <summary>
        /// Retrieves all notifications created within a specified date range.
        /// </summary>
        /// <param name="startTimeUTC">The start date as Unix milliseconds since epoch (UTC).</param>
        /// <param name="endTimeUTC">The end date as Unix milliseconds since epoch (UTC).</param>
        /// <returns>A list of <see cref="NotificationViewModel"/> objects containing all notifications created between the specified dates, ordered by creation time in descending order.</returns>
        Task<List<NotificationFullViewModel>> GetNotificationsBetweenDatesAsync(long startTimeUTC, long endTimeUTC);

        /// <summary>
        /// Retrieves all notifications for a specific user created within a specified date range.
        /// </summary>
        /// <param name="username">The username of the user to retrieve notifications for.</param>
        /// <param name="startTimeUTC">The start date as Unix milliseconds since epoch (UTC).</param>
        /// <param name="endTimeUTC">The end date as Unix milliseconds since epoch (UTC).</param>
        /// <returns>A list of <see cref="NotificationViewModel"/> objects containing the user's notifications created between the specified dates, ordered by creation time in descending order.</returns>
        Task<List<NotificationFullViewModel>> GetUserNotificationsBetweenDatesAsync(string username, long startTimeUTC, long endTimeUTC);

        /// <summary>
        /// Creates a new in-app notification.
        /// </summary>
        /// <param name="request">The notification details.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        Task CreateNotificationAsync(CreateNotificationRequest request);
    }
}
