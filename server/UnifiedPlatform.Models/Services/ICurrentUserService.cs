namespace UnifiedPlatform.Models.Services;

public interface ICurrentUserService
{
    string UnknownUserName { get; }
    string GetCurrentUser();
    string GetCurrentUserId();
    Task<bool> IsInAnySecurityGroup(IEnumerable<string> securityGroups);
}
