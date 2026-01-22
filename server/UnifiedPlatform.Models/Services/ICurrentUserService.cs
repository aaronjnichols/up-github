namespace UnifiedPlatform.Models.Services;

public interface ICurrentUserService
{
    string UnknownUserName { get; }
    string GetCurrentUser();
    Task<bool> IsInAnySecurityGroup(IEnumerable<string> securityGroups);
}
