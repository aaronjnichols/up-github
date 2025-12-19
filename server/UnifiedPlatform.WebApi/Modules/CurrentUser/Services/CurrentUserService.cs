using UnifiedPlatform.Models.Services;

namespace UnifiedPlatform.WebApi.Modules.CurrentUser.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public string UnknownUserName => "Unknown";

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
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

    public bool HasClaim(string claimValue)
    {
        var claims = new List<string>();
        var modules = _httpContextAccessor.HttpContext?.RequestServices.GetService(typeof(IEnumerable<IModule>)) as IEnumerable<IModule>;

        if (modules != null)
        {
            foreach (var module in modules)
            {
                module.AddClaims(_httpContextAccessor, claims);
            }
        }

        return claims.Any(x => x.Equals(claimValue, StringComparison.OrdinalIgnoreCase));
    }
}
