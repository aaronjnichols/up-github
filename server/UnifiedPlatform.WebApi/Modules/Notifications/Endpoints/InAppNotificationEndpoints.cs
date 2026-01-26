using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.Notifications.Security;
using UnifiedPlatform.WebApi.Modules.Notifications.Services;
using UnifiedPlatform.WebApi.Modules.Notifications.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Notifications.Endpoints
{
    public static class InAppNotificationEndpoints
    {
        public static void AddInAppNotificationEndpoints(this WebApplication app, IModule module)
        {
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "inapp"), GetPendingNotifications)
                .WithName("GetPendingInAppNotifications")
                .WithSummary("Get pending in-app notifications for the current user")
                .Produces<List<InAppNotificationViewModel>>(StatusCodes.Status200OK)
                .RequireAuthorization(NotificationAuthorizationPolicies.NotificationUserVerification);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "inapp/unread-count"), GetUnreadCount)
                .WithName("GetUnreadInAppNotificationCount")
                .WithSummary("Get the count of unread in-app notifications for the current user")
                .Produces<int>(StatusCodes.Status200OK)
                .RequireAuthorization(NotificationAuthorizationPolicies.NotificationUserVerification);

            app.MapPut(UrlExtensions.CombineUrlPath(module.RootPath, "inapp/{id}/read"), MarkNotificationAsRead)
                .WithName("MarkInAppNotificationAsRead")
                .WithSummary("Mark an in-app notification as read")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(NotificationAuthorizationPolicies.NotificationUserVerification);
        }

        private static async Task<IResult> GetPendingNotifications(
            INotificationService notificationService,
            ICurrentUserService currentUserService)
        {
            var username = currentUserService.GetCurrentUser();
            var notifications = await notificationService.GetPendingInAppNotificationsAsync(username);
            return Results.Ok(notifications);
        }

        private static async Task<IResult> GetUnreadCount(
            INotificationService notificationService,
            ICurrentUserService currentUserService)
        {
            var username = currentUserService.GetCurrentUser();
            var count = await notificationService.GetUnreadInAppNotificationCountAsync(username);
            return Results.Ok(count);
        }

        private static async Task<IResult> MarkNotificationAsRead(
            int id,
            INotificationService notificationService,
            ICurrentUserService currentUserService)
        {
            var username = currentUserService.GetCurrentUser();
            await notificationService.MarkAsReadAsync(id, username);
            return Results.NoContent();
        }
    }
}
