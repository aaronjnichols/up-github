using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.Services;

namespace UnifiedPlatform.WebApi.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IUserService _userService;

    public string UnknownUserName => "Unknown";

    public CurrentUserService(
        IHttpContextAccessor httpContextAccessor,
        IUserService userService
    )
    {
        _httpContextAccessor = httpContextAccessor;
        _userService = userService;
    }

    public string GetCurrentUser()
    {
        var identityName = _httpContextAccessor.HttpContext?.User?.Identity?.Name;
        if (string.IsNullOrWhiteSpace(identityName))
            return UnknownUserName;

        if (identityName.Contains("\\"))
            return identityName.Split('\\')[^1];

        return identityName;
    }

    public string GetCurrentUserId()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user == null) return UnknownUserName;

        var oidClaim = user.FindFirst("http://schemas.microsoft.com/identity/claims/objectidentifier")
                       ?? user.FindFirst("oid");

        return oidClaim?.Value ?? GetCurrentUser();
    }

    public async Task<bool> IsInAnySecurityGroup(IEnumerable<string> securityGroups)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var username = GetCurrentUser();
        if (user == null) return false;

        foreach (var securityGroup in securityGroups)
        {
            if (user.IsInRole(securityGroup))
                return true;

            var entraGroupId = Guid.TryParse(securityGroup, out var guid) ? guid : (Guid?)null;

            if (entraGroupId.HasValue)
            {
                var isUserInGroup = await _userService.IsUserInGroupAsync(username, entraGroupId.Value);

                if (isUserInGroup)
                    return true;
            }
        }

        return false;
    }
}
