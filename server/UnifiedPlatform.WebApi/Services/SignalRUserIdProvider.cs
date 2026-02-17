using Microsoft.AspNetCore.SignalR;

namespace UnifiedPlatform.WebApi.Services;

public class SignalRUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection)
    {
        var identityName = connection.User?.Identity?.Name;

        if (string.IsNullOrWhiteSpace(identityName))
            return null;

        if (identityName.Contains("\\"))
            return identityName.Split('\\')[^1];

        return identityName;
    }
}
