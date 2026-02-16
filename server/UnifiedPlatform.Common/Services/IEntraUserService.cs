using UnifiedPlatform.Models.dboSchema;

namespace UnifiedPlatform.Common.Services;

/// <summary>
/// Service for managing user identities synced from Microsoft Entra ID (Azure Active Directory).
/// Provides user lookup, creation, and synchronization with Microsoft Graph API.
/// </summary>
public interface IEntraUserService
{
    /// <summary>
    /// Gets an existing user by Entra ID, email, or User Principal Name, or creates a new user if not found.
    /// Handles identity conflicts by merging duplicate records and resolving SAM account names to Entra IDs.
    /// </summary>
    /// <param name="entraId">The Entra ID (Azure AD object ID), SAM account name, or user principal name.</param>
    /// <param name="email">The user's email address.</param>
    /// <param name="displayName">The user's display name.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>The existing or newly created EntraUser entity.</returns>
    Task<EntraUser> GetOrCreateUserAsync(string entraId, string email, string displayName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a user by their Entra ID (Azure AD object GUID).
    /// </summary>
    /// <param name="entraId">The Entra ID (Azure AD object ID).</param>
    /// <returns>The user if found and not deleted, otherwise null.</returns>
    Task<EntraUser?> GetUserByEntraIdAsync(string entraId);

    /// <summary>
    /// Retrieves a user by their internal database ID.
    /// </summary>
    /// <param name="id">The internal database ID of the user.</param>
    /// <returns>The user if found and not deleted, otherwise null.</returns>
    Task<EntraUser?> GetUserByIdAsync(int id);

    /// <summary>
    /// Retrieves a user by their email address.
    /// </summary>
    /// <param name="email">The user's email address.</param>
    /// <returns>The user if found and not deleted, otherwise null.</returns>
    Task<EntraUser?> GetUserByEmailAsync(string email);

    /// <summary>
    /// Refreshes user details from Microsoft Graph API.
    /// Updates display name, email, job title, department, office location, and last synced timestamp.
    /// Also resolves SAM account names to Entra IDs if necessary.
    /// </summary>
    /// <param name="userId">The internal database ID of the user to refresh.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>True if the user was successfully refreshed, false if the user was not found or no data was available.</returns>
    Task<bool> RefreshUserFromGraphAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves multiple users by their internal database IDs.
    /// </summary>
    /// <param name="ids">The collection of internal database IDs.</param>
    /// <returns>Collection of users that are not deleted.</returns>
    Task<IEnumerable<EntraUser>> GetUsersByIdsAsync(IEnumerable<int> ids);

    /// <summary>
    /// Synchronizes the user's profile photo from Microsoft Graph API to Azure Blob Storage.
    /// Updates the PhotoBlobUri field in the user record.
    /// </summary>
    /// <param name="userId">The internal database ID of the user whose photo to sync.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>True if the photo was successfully synced, false if the user was not found or no photo was available.</returns>
    Task<bool> SyncUserPhotoAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves all non-deleted Entra users from the database.
    /// </summary>
    /// <returns>Collection of all active EntraUser records.</returns>
    Task<IEnumerable<EntraUser>> GetAllUsersAsync();

    /// <summary>
    /// Attempts to resolve a username (SAM account name), Entra ID, or UPN to an email address.
    /// </summary>
    /// <param name="identifier">The identifier to resolve.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>The resolved email address, or null if resolution fails.</returns>
    Task<string?> ResolveEmailAsync(string identifier, CancellationToken cancellationToken = default);
}
