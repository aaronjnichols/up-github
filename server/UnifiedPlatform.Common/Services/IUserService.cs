namespace UnifiedPlatform.Common.Services
{
    public interface IUserService
    {
        Task<string?> GetUserIdAsync(string username);
        Task<bool> IsUserInGroupAsync(string userPrincipalName, Guid groupId);
        Task<List<Guid>> GetUserGroupMembershipsAsync(string userPrincipalName);
    }
}
