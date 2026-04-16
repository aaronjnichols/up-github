using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Graph.Models;
using Microsoft.Graph.Models.ODataErrors;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;

namespace UnifiedPlatform.Common.Services;

public class EntraUserService : IEntraUserService
{
    private readonly UnifiedPlatformDataContext _context;
    private readonly IGraphServiceClientWrapper _graphClient;
    private readonly IFileService _fileService;
    private readonly IConfigurationService _configService;
    private readonly ILogger<EntraUserService> _logger;

    public EntraUserService(
        UnifiedPlatformDataContext context,
        IGraphServiceClientWrapper graphClient,
        IFileService fileService,
        IConfigurationService configService,
        ILogger<EntraUserService> logger)
    {
        _context = context;
        _graphClient = graphClient;
        _fileService = fileService;
        _configService = configService;
        _logger = logger;
    }

    public async Task<EntraUser> GetOrCreateUserAsync(string entraId, string email, string displayName, CancellationToken cancellationToken = default)
    {
        entraId = await ResolveEntraIdAsync(entraId, cancellationToken);

        var matches = await _context.EntraUsers
            .Where(u => u.EntraId == entraId || u.Email == email || u.UserPrincipalName == email)
            .ToListAsync(cancellationToken);

        var matchByEntraId = matches.FirstOrDefault(u => u.EntraId == entraId);
        var matchByEmail = matches.FirstOrDefault(u => u.Email == email || u.UserPrincipalName == email);

        if (matchByEntraId != null && matchByEmail != null && matchByEntraId.Id != matchByEmail.Id)
        {
            _logger.LogWarning("Identity conflict for {Email}. Freeing up EntraId {EntraId} from record {OldId} to assign to record {NewId}.", email, entraId, matchByEntraId.Id, matchByEmail.Id);

            matchByEntraId.EntraId = $"conflict_{matchByEntraId.Id}_{matchByEntraId.EntraId}";
            matchByEntraId.IsDeleted = true;

            matchByEmail.EntraId = entraId;
            matchByEmail.Email = email;
            matchByEmail.DisplayName = displayName;
            matchByEmail.IsDeleted = false;
            matchByEmail.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            await _context.SaveChangesAsync(cancellationToken);
            return matchByEmail;
        }

        var existingUser = matchByEntraId ?? matchByEmail;
        if (existingUser != null)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var needsUpdate = existingUser.EntraId != entraId || existingUser.Email != email || existingUser.IsDeleted;
            var needsSync = now - existingUser.LastSyncedUtc > 86400000; // 24 hours

            if (needsUpdate || needsSync)
            {
                existingUser.EntraId = entraId;
                existingUser.Email = email;
                existingUser.DisplayName = displayName;
                existingUser.IsDeleted = false;
                existingUser.ModifiedUtc = now;
                try
                {
                    await _context.SaveChangesAsync(cancellationToken);
                }
                catch (DbUpdateException ex) when (IsDuplicateEntraIdViolation(ex))
                {
                    _logger.LogInformation(
                        ex,
                        "Concurrent EntraUser update detected for EntraId {EntraId}. Reloading existing record.",
                        entraId);
                    _context.Entry(existingUser).State = EntityState.Detached;
                    var concurrentUser = await FindMatchingUserAsync(entraId, email, cancellationToken);
                    if (concurrentUser != null)
                    {
                        return concurrentUser;
                    }

                    throw;
                }

                if (needsSync)
                {
                    try
                    {
                        await RefreshUserFromGraphAsync(existingUser.Id, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to refresh user {UserId} from Graph during GetOrCreate", existingUser.Id);
                    }

                    try
                    {
                        await SyncUserPhotoAsync(existingUser.Id, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to sync photo for user {UserId} during GetOrCreate", existingUser.Id);
                    }
                }
            }

            return existingUser;
        }

        var nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var newUser = new EntraUser
        {
            EntraId = entraId,
            Email = email,
            DisplayName = displayName,
            LastSyncedUtc = 0,
            CreatedUtc = nowMs,
            ModifiedUtc = nowMs,
            IsDeleted = false
        };

        _context.EntraUsers.Add(newUser);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsDuplicateEntraIdViolation(ex))
        {
            _logger.LogInformation(
                ex,
                "Concurrent EntraUser insert detected for EntraId {EntraId}. Returning existing record.",
                entraId);
            _context.Entry(newUser).State = EntityState.Detached;
            var concurrentUser = await FindMatchingUserAsync(entraId, email, cancellationToken);
            if (concurrentUser != null)
            {
                return concurrentUser;
            }

            throw;
        }

        try
        {
            await RefreshUserFromGraphAsync(newUser.Id, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to refresh new user {UserId} from Graph during GetOrCreate", newUser.Id);
        }

        try
        {
            await SyncUserPhotoAsync(newUser.Id, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to sync photo for new user {UserId} during GetOrCreate", newUser.Id);
        }

        return newUser;
    }

    public async Task<EntraUser?> GetUserByEntraIdAsync(string entraId)
    {
        return await _context.EntraUsers
            .FirstOrDefaultAsync(u => u.EntraId == entraId && !u.IsDeleted);
    }

    public async Task<EntraUser?> GetUserByIdAsync(int id)
    {
        return await _context.EntraUsers
            .FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);
    }

    public async Task<EntraUser?> GetUserByEmailAsync(string email)
    {
        return await _context.EntraUsers
            .FirstOrDefaultAsync(u => u.Email == email && !u.IsDeleted);
    }

    public async Task<IEnumerable<EntraUser>> GetUsersByIdsAsync(IEnumerable<int> ids)
    {
        return await _context.EntraUsers
            .Where(u => ids.Contains(u.Id) && !u.IsDeleted)
            .ToListAsync();
    }

    public async Task<bool> RefreshUserFromGraphAsync(int userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var user = await _context.EntraUsers.FindAsync([userId], cancellationToken);
            if (user == null) return false;

            User? graphUser = null;

            if (Guid.TryParse(user.EntraId, out _) || user.EntraId.Contains("@"))
            {
                graphUser = await _graphClient.Client.Users[user.EntraId]
                    .GetAsync(config =>
                    {
                        config.QueryParameters.Select =
                        [
                            "id", "displayName", "mail", "userPrincipalName",
                            "jobTitle", "department", "officeLocation"
                        ];
                    });
            }
            else
            {
                var users = await _graphClient.GetUsersAsync($"onPremisesSamAccountName eq '{user.EntraId}'");
                graphUser = users?.Value?.FirstOrDefault();
            }

            if (graphUser == null)
            {
                _logger.LogWarning("No Graph user found for user {UserId} with EntraId {EntraId}", userId, user.EntraId);
                return false;
            }

            var resolvedEntraId = graphUser.Id ?? user.EntraId;

            // Check if another user already has this EntraId (collision)
            var duplicate = await _context.EntraUsers
                .FirstOrDefaultAsync(u => u.Id != user.Id && u.EntraId == resolvedEntraId, cancellationToken);

            if (duplicate != null)
            {
                _logger.LogWarning("Identity collision detected for user {UserId} with resolved GUID {EntraId}. Record {DuplicateId} already has this GUID.", user.Id, resolvedEntraId, duplicate.Id);
                // Instead of failing, we'll keep the current EntraId (which is likely a SAM account name)
                // and just update other details. Or we could just return and let it be.
                // For now, let's just update other fields but NOT the EntraId to avoid the UQ violation.
            }
            else
            {
                user.EntraId = resolvedEntraId;
            }

            user.DisplayName = graphUser.DisplayName ?? user.DisplayName;
            user.Email = graphUser.Mail ?? graphUser.UserPrincipalName ?? user.Email;
            user.UserPrincipalName = graphUser.UserPrincipalName;
            user.JobTitle = graphUser.JobTitle;
            user.Department = graphUser.Department;
            user.OfficeLocation = graphUser.OfficeLocation;
            user.LastSyncedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            user.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to refresh user {UserId} from Graph", userId);
            throw;
        }
    }

    private async Task<string> ResolveEntraIdAsync(string entraId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(entraId) || Guid.TryParse(entraId, out _) || entraId.Contains("@"))
        {
            return entraId;
        }

        try
        {
            var users = await _graphClient.GetUsersAsync($"onPremisesSamAccountName eq '{entraId}'");
            var resolvedId = users?.Value?.FirstOrDefault()?.Id;

            if (resolvedId != null)
            {
                return resolvedId;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to resolve SAM account name {SamAccountName} to Entra ID", entraId);
        }

        return entraId;
    }

    public async Task<bool> SyncUserPhotoAsync(int userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var user = await _context.EntraUsers.FindAsync([userId], cancellationToken);
            if (user == null) return false;

            var photoStream = await _graphClient.Client.Users[user.EntraId].Photo.Content.GetAsync();
            if (photoStream == null) return false;

            using var memoryStream = new MemoryStream();
            await photoStream.CopyToAsync(memoryStream);
            var photoBytes = memoryStream.ToArray();

            var fileContent = new FileContent
            {
                FileName = $"{user.EntraId}.jpg",
                ContentType = "image/jpeg",
                Bytes = photoBytes
            };

            var containerName = _configService.EntraUserConfig.PhotoContainerName;
            var existingAttachmentId = await ResolveAttachmentIdFromPhotoUriAsync(user.PhotoBlobUri, cancellationToken);
            FileAttachmentViewModel attachment;

            if (existingAttachmentId.HasValue)
            {
                var existingPhoto = await _fileService.DownloadAttachment(containerName, existingAttachmentId.Value);
                if (existingPhoto?.Bytes is not null && existingPhoto.Bytes.SequenceEqual(photoBytes))
                {
                    return true;
                }

                attachment = await _fileService.UpdateAttachment(containerName, existingAttachmentId.Value, fileContent, null)
                    ?? await _fileService.UploadAttachment(containerName, fileContent, null);
            }
            else
            {
                attachment = await _fileService.UploadAttachment(containerName, fileContent, null);
            }

            user.PhotoBlobUri = attachment.AzureUri;
            user.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (ODataError ex) when (IsMissingPhotoError(ex))
        {
            _logger.LogInformation("No profile photo found in Graph for user {UserId}", userId);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to sync photo for user {UserId}", userId);
            throw;
        }
    }

    public async Task<IEnumerable<EntraUser>> GetAllUsersAsync()
    {
        return await _context.EntraUsers
            .Where(u => !u.IsDeleted)
            .OrderBy(u => u.DisplayName)
            .ToListAsync();
    }

    public async Task<string?> ResolveEmailAsync(string identifier, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(identifier)) return null;
        var normalizedIdentifier = identifier.Trim();
        if (normalizedIdentifier.Contains("@")) return normalizedIdentifier;

        var user = await _context.EntraUsers
            .Where(u => !u.IsDeleted)
            .FirstOrDefaultAsync(u =>
                u.EntraId == normalizedIdentifier
                || u.Email == normalizedIdentifier
                || u.UserPrincipalName == normalizedIdentifier, cancellationToken);

        if (user != null && !string.IsNullOrEmpty(user.Email)) return user.Email;

        var upnMatches = await _context.EntraUsers
            .Where(u => !u.IsDeleted
                && !string.IsNullOrEmpty(u.Email)
                && u.UserPrincipalName != null
                && u.UserPrincipalName.StartsWith(normalizedIdentifier + "@"))
            .Select(u => u.Email)
            .Distinct()
            .Take(2)
            .ToListAsync(cancellationToken);

        if (upnMatches.Count == 1)
        {
            return upnMatches[0];
        }

        try
        {
            var isGuid = Guid.TryParse(normalizedIdentifier, out _);
            var sanitizedIdentifier = SanitizeODataValue(normalizedIdentifier);
            var filter = isGuid
                ? $"id eq '{sanitizedIdentifier}'"
                : $"onPremisesSamAccountName eq '{sanitizedIdentifier}' or userPrincipalName eq '{sanitizedIdentifier}'";

            var users = await _graphClient.GetUsersAsync(filter);
            var graphUser = users?.Value?.FirstOrDefault();

            if (graphUser != null)
            {
                var email = graphUser.Mail ?? graphUser.UserPrincipalName;
                if (!string.IsNullOrEmpty(email))
                {
                    // Update/Create local record to speed up future lookups
                    await GetOrCreateUserAsync(graphUser.Id!, email, graphUser.DisplayName ?? normalizedIdentifier, cancellationToken);
                    return email;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to resolve identifier {Identifier} via Graph", normalizedIdentifier);
        }

        return null;
    }

    private static string SanitizeODataValue(string value)
    {
        return value.Replace("'", "''");
    }

    private async Task<int?> ResolveAttachmentIdFromPhotoUriAsync(string? photoBlobUri, CancellationToken cancellationToken)
    {
        if (!TryGetBlobIdFromUri(photoBlobUri, out var blobId))
        {
            return null;
        }

        var attachmentId = await _context.FileAttachments
            .Where(f => f.UniqueId == blobId)
            .Select(f => (int?)f.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return attachmentId;
    }

    private static bool TryGetBlobIdFromUri(string? photoBlobUri, out Guid blobId)
    {
        blobId = Guid.Empty;
        if (string.IsNullOrWhiteSpace(photoBlobUri) || !Uri.TryCreate(photoBlobUri, UriKind.Absolute, out var uri))
        {
            return false;
        }

        var blobName = uri.Segments.LastOrDefault()?.Trim('/');
        return blobName is not null && Guid.TryParse(blobName, out blobId);
    }

    private static bool IsMissingPhotoError(ODataError error)
    {
        var code = error.Error?.Code ?? string.Empty;
        var message = error.Error?.Message ?? error.ToString();
        return code.Contains("ImageNotFound", StringComparison.OrdinalIgnoreCase)
            || code.Contains("ItemNotFound", StringComparison.OrdinalIgnoreCase)
            || message.Contains("ImageNotFoundException", StringComparison.OrdinalIgnoreCase)
            || message.Contains("ImageNotFound", StringComparison.OrdinalIgnoreCase);
    }

    private async Task<EntraUser?> FindMatchingUserAsync(string entraId, string email, CancellationToken cancellationToken)
    {
        return await _context.EntraUsers
            .Where(u => !u.IsDeleted && (u.EntraId == entraId || u.Email == email || u.UserPrincipalName == email))
            .OrderByDescending(u => u.EntraId == entraId)
            .ThenByDescending(u => u.Email == email || u.UserPrincipalName == email)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static bool IsDuplicateEntraIdViolation(DbUpdateException exception)
    {
        return exception.InnerException is SqlException sqlException
            && (sqlException.Number == 2601 || sqlException.Number == 2627)
            && sqlException.Message.Contains("UQ_EntraUsers_EntraId", StringComparison.OrdinalIgnoreCase);
    }
}
