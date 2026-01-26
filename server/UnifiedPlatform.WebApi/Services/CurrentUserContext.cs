using UnifiedPlatform.Models;

namespace UnifiedPlatform.WebApi.Services;

/// <summary>
/// Implements ICurrentUserContext by extracting user info directly from HttpContext.
/// This avoids a circular dependency: DbContext doesn't need to depend on ICurrentUserService,
/// which would create a chain leading back to DbContext through logging.
/// </summary>
public class CurrentUserContext : ICurrentUserContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string GetCurrentUser()
    {
        const string unknownUserName = "Unknown";
        var identityName = _httpContextAccessor.HttpContext?.User?.Identity?.Name;

        if (string.IsNullOrWhiteSpace(identityName))
            return unknownUserName;

        if (identityName.Contains("\\"))
            return identityName.Split('\\')[^1];

        return identityName;
    }
}
