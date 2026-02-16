using UnifiedPlatform.Common.Models;

namespace UnifiedPlatform.Common.Services
{
    public interface IUserService
    {
        /// <summary>
        /// Retrieves the Microsoft Entra ID for a user based on their SAM account name.
        /// </summary>
        /// <param name="username">The SAM account name of the user.</param>
        /// <returns>The Entra ID string if found; otherwise, null.</returns>
        Task<string?> GetUserIdAsync(string username);

        /// <summary>
        /// Retrieves user details including Email (UserPrincipalName) and DisplayName from Microsoft Graph.
        /// </summary>
        /// <param name="username">The SAM account name of the user.</param>
        /// <returns>A <see cref="UserDetails"/> record if found; otherwise, null.</returns>
        Task<UserDetails?> GetUserDetailsAsync(string username);

        /// <summary>
        /// Checks if a user is a member of a specific Microsoft Entra group.
        /// </summary>
        /// <param name="userPrincipalName">The User Principal Name of the user.</param>
        /// <param name="groupId">The GUID of the Entra group.</param>
        /// <returns>True if the user is a member; otherwise, false.</returns>
        Task<bool> IsUserInGroupAsync(string userPrincipalName, Guid groupId);

        /// <summary>
        /// Retrieves a list of all Microsoft Entra group GUIDs the specified user belongs to.
        /// </summary>
        /// <param name="userPrincipalName">The User Principal Name of the user.</param>
        /// <returns>A list of group GUIDs.</returns>
        Task<List<Guid>> GetUserGroupMembershipsAsync(string userPrincipalName);
    }

}

