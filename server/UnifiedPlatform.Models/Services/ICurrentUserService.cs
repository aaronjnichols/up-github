namespace UnifiedPlatform.Models.Services;

public interface ICurrentUserService
{
    string UnknownUserName { get; }
    string GetCurrentUser();
    bool HasClaim(string claimValue);
}
