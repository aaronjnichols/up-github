using UnifiedPlatform.WebApi.Hubs;

namespace UnifiedPlatform.WebApi.Services;

public interface INotificationService
{
    Task SendToUserAsync(string username, string title, string message, NotificationType type = NotificationType.Info);
}

public class NotificationService : INotificationService
{
    private readonly IMainHubContext _hubContext;

    public NotificationService(IMainHubContext hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task SendToUserAsync(string username, string title, string message, NotificationType type = NotificationType.Info)
    {
        var userClient = _hubContext.Clients.User(username);
        if (userClient != null)
        {
            await userClient.SendCoreAsync("Notifications_Received", new object[]
            {
                new
                {
                    Title = title,
                    Message = message,
                    Type = type.ToString().ToLower(),
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                }
            });
        }
    }
}

public enum NotificationType
{
    Success,
    Error,
    Warning,
    Info
}
