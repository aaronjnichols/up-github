namespace UnifiedPlatform.Models.Services;

public interface ICurrentUserService
{
    string UnknownUserName { get; }
    string GetCurrentUser();
    Task<bool> IsInSecurityGroup(string securityGroupList);
}
