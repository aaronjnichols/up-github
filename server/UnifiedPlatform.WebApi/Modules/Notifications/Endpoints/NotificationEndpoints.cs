using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.Notifications.Security;
using UnifiedPlatform.WebApi.Modules.Notifications.Services;
using UnifiedPlatform.WebApi.Modules.Notifications.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Notifications.Endpoints
{
    public static class NotificationEndpoints
    {
        public static void AddNotificationEndpoints(this WebApplication app, IModule module)
        {
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "all"), GetAllNotifications)
                .WithName("GetAllNotifications")
                .WithSummary("Get all notifications between two dates")
                .Produces<List<NotificationFullViewModel>>(StatusCodes.Status200OK)
                .RequireAuthorization(NotificationAuthorizationPolicies.NotificationAdminVerification);

            app.MapGet(module.RootPath, GetCurrentUserNotifications)
                .WithName("GetCurrentUserNotifications")
                .WithSummary("Get current user's notifications between two dates")
                .Produces<List<NotificationViewModel>>(StatusCodes.Status200OK);

            app.MapPost(module.RootPath, CreateNotification)
                .WithName("CreateNotification")
                .WithSummary("Create a new in-app notification")
                .RequireAuthorization(NotificationAuthorizationPolicies.NotificationAdminVerification)
                .Produces(StatusCodes.Status201Created);
        }

        private static async Task<IResult> CreateNotification(
            CreateNotificationRequest request,
            INotificationService notificationService)
        {
            await notificationService.CreateNotificationAsync(request);
            return Results.Created($"/notifications", null);
        }

        /// <summary>
        /// Retrieves all notifications for the current user created between the specified start and end dates.
        /// </summary>
        /// <param name="startDateUnixMs">The start date as Unix milliseconds since epoch (UTC). Passed as query parameter 'startDate'.</param>
        /// <param name="endDateUnixMs">The end date as Unix milliseconds since epoch (UTC). Passed as query parameter 'endDate'.</param>
        /// <param name="currentUserService">The current user service to get current user info.</param>
        /// <param name="notificationService">The notification service instance.</param>
        /// <returns>An IResult containing the list of notifications or an error response.</returns>
        private static async Task<IResult> GetCurrentUserNotifications(
            long startDateUnixMs,
            long endDateUnixMs,
            ICurrentUserService currentUserService,
            INotificationService notificationService)
        {
            var username = currentUserService.GetCurrentUser();
            if (string.IsNullOrEmpty(username) || username == currentUserService.UnknownUserName)
            {
                return Results.Unauthorized();
            }

            var notifications = await notificationService.GetUserNotificationsBetweenDatesAsync(username, startDateUnixMs, endDateUnixMs);
            return Results.Ok(notifications.Select(ToViewModel));
        }

        /// <summary>
        /// Retrieves all notifications created between the specified start and end dates.
        /// </summary>
        /// <param name="startDateUnixMs">The start date as Unix milliseconds since epoch (UTC). Passed as query parameter 'startDate'.</param>
        /// <param name="endDateUnixMs">The end date as Unix milliseconds since epoch (UTC). Passed as query parameter 'endDate'.</param>
        /// <param name="notificationService">The notification service instance.</param>
        /// <returns>An IResult containing the list of notifications or an error response.</returns>
        private static async Task<IResult> GetAllNotifications(
            long startDateUnixMs,
            long endDateUnixMs,
            INotificationService notificationService)
        {
            var notifications = await notificationService.GetNotificationsBetweenDatesAsync(startDateUnixMs, endDateUnixMs);
            return Results.Ok(notifications);
        }

        private static NotificationViewModel ToViewModel(NotificationFullViewModel fullModel)
        {
            return new NotificationViewModel
            {
                Id = fullModel.Id,
                Type = fullModel.Type,
                Subject = fullModel.Subject,
                Body = fullModel.Body,
                IsHtml = fullModel.IsHtml,
                Metadata = fullModel.Metadata,
                Priority = fullModel.Priority,
                CreatedUtc = fullModel.CreatedUtc,
                CreatedBy = fullModel.CreatedBy,
                ScheduledSendTimeUtc = fullModel.ScheduledSendTimeUtc,
                SentTimeUtc = fullModel.SentTimeUtc,
                ReadTimeUtc = fullModel.ReadTimeUtc,
                Status = fullModel.Status,
            };
        }
    }
}
