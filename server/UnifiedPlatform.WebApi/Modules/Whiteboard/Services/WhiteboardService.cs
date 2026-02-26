using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.WhiteboardSchema;
using UnifiedPlatform.WebApi.Modules.Whiteboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Whiteboard.Services;

public class WhiteboardService : IWhiteboardService
{
    private sealed record BoardAuthorization(string CreatedBy, HashSet<int> MemberUserIds, HashSet<string> MemberIdentities);
    private sealed record ResolvedUserAccess(string Identity, string Username, int? EntraUserId);

    private readonly UnifiedPlatformDataContext _context;
    private readonly IMemoryCache _memoryCache;
    private readonly IEntraUserService _entraUserService;
    private readonly IGraphServiceClientWrapper _graphClient;
    private readonly ILogger<WhiteboardService> _logger;
    private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public WhiteboardService(UnifiedPlatformDataContext context, IMemoryCache memoryCache, IEntraUserService entraUserService, IGraphServiceClientWrapper graphClient, ILogger<WhiteboardService> logger)
    {
        _context = context;
        _memoryCache = memoryCache;
        _entraUserService = entraUserService;
        _graphClient = graphClient;
        _logger = logger;
    }

    public async Task<List<WhiteboardBoardViewModel>> GetBoardsAsync(string userEmail)
    {
        var userAccess = await ResolveUserAccessAsync(userEmail);
        var boards = await _context.WhiteboardBoards
            .Include(b => b.WhiteboardBoardMembers).ThenInclude(m => m.EntraUser)
            .Where(b => !b.IsDeleted && (
                b.CreatedBy.ToLower() == userAccess.Identity ||
                b.CreatedBy.ToLower() == userAccess.Username ||
                b.CreatedBy.ToLower().StartsWith(userAccess.Username + "@") ||
                b.WhiteboardBoardMembers.Any(m => !m.IsDeleted && (
                    (userAccess.EntraUserId.HasValue && m.EntraUserId == userAccess.EntraUserId.Value) ||
                    m.EntraUser.Email.ToLower() == userAccess.Identity ||
                    (m.EntraUser.UserPrincipalName != null && m.EntraUser.UserPrincipalName.ToLower() == userAccess.Identity) ||
                    m.EntraUser.Email.ToLower().StartsWith(userAccess.Username + "@") ||
                    (m.EntraUser.UserPrincipalName != null && m.EntraUser.UserPrincipalName.ToLower().StartsWith(userAccess.Username + "@"))
                ))
            ))
            .OrderByDescending(b => b.ModifiedUtc)
            .ToListAsync();

        var result = new List<WhiteboardBoardViewModel>();
        foreach (var board in boards)
        {
            result.Add(await MapToViewModelAsync(board, userEmail));
        }
        return result;
    }

    public async Task<WhiteboardBoardViewModel?> GetBoardAsync(int id, string userEmail)
    {
        var userAccess = await ResolveUserAccessAsync(userEmail);
        var board = await _context.WhiteboardBoards
            .Include(b => b.WhiteboardBoardMembers).ThenInclude(m => m.EntraUser)
            .FirstOrDefaultAsync(b => b.Id == id && !b.IsDeleted && (
                b.CreatedBy.ToLower() == userAccess.Identity ||
                b.CreatedBy.ToLower() == userAccess.Username ||
                b.CreatedBy.ToLower().StartsWith(userAccess.Username + "@") ||
                b.WhiteboardBoardMembers.Any(m => !m.IsDeleted && (
                    (userAccess.EntraUserId.HasValue && m.EntraUserId == userAccess.EntraUserId.Value) ||
                    m.EntraUser.Email.ToLower() == userAccess.Identity ||
                    (m.EntraUser.UserPrincipalName != null && m.EntraUser.UserPrincipalName.ToLower() == userAccess.Identity) ||
                    m.EntraUser.Email.ToLower().StartsWith(userAccess.Username + "@") ||
                    (m.EntraUser.UserPrincipalName != null && m.EntraUser.UserPrincipalName.ToLower().StartsWith(userAccess.Username + "@"))
                ))
            ));

        return board != null ? await MapToViewModelAsync(board, userEmail) : null;
    }

    public async Task<WhiteboardBoardViewModel> CreateBoardAsync(WhiteboardBoardViewModel boardVm, string userEmail)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var board = new WhiteboardBoard
        {
            Name = boardVm.Name,
            ElementsJson = boardVm.ElementsJson,
            ViewportJson = boardVm.ViewportJson,
            CreatedBy = userEmail,
            CreatedUtc = now,
            ModifiedBy = userEmail,
            ModifiedUtc = now,
            IsDeleted = false
        };

        _context.WhiteboardBoards.Add(board);
        await _context.SaveChangesAsync();

        return await MapToViewModelAsync(board, userEmail);
    }

    public async Task<WhiteboardBoardViewModel?> UpdateBoardAsync(int id, WhiteboardBoardViewModel boardVm, string userEmail)
    {
        Console.WriteLine($"[DEBUG] UpdateBoardAsync called for ID: {id}, User: {userEmail}");
        var board = await _context.WhiteboardBoards
            .Include(b => b.WhiteboardBoardMembers).ThenInclude(m => m.EntraUser)
            .FirstOrDefaultAsync(b => b.Id == id && !b.IsDeleted);

        if (board == null) return null;

        // Only Admin or Creator can update board settings
        bool isAdmin = board.CreatedBy == userEmail ||
                       board.WhiteboardBoardMembers.Any(m => IsMemberIdentityMatch(m.EntraUser.Email, m.EntraUser.UserPrincipalName, userEmail) && m.Role == "Admin" && !m.IsDeleted);

        if (!isAdmin) throw new UnauthorizedAccessException("Only admins can update board settings");

        board.Name = boardVm.Name;
        board.ElementsJson = boardVm.ElementsJson;
        board.ViewportJson = boardVm.ViewportJson;
        board.ModifiedBy = userEmail;
        board.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw;
        }

        return await MapToViewModelAsync(board, userEmail);
    }

    public async Task<bool> DeleteBoardAsync(int id, string userEmail)
    {
        var board = await _context.WhiteboardBoards
            .Include(b => b.WhiteboardBoardMembers).ThenInclude(m => m.EntraUser)
            .FirstOrDefaultAsync(b => b.Id == id && !b.IsDeleted);

        if (board == null) return false;

        // Only Admin or Creator can delete boards
        bool isAdmin = board.CreatedBy == userEmail ||
                       board.WhiteboardBoardMembers.Any(m => IsMemberIdentityMatch(m.EntraUser.Email, m.EntraUser.UserPrincipalName, userEmail) && m.Role == "Admin" && !m.IsDeleted);

        if (!isAdmin) throw new UnauthorizedAccessException("Only admins can delete boards");

        board.IsDeleted = true;
        board.ModifiedBy = userEmail;
        board.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        await _context.SaveChangesAsync();
        InvalidateBoardAuthorizationCache(id);
        return true;
    }

    private string GetBoardAuthorizationCacheKey(int boardId) => $"whiteboard-auth-{boardId}";

    private async Task<BoardAuthorization?> GetBoardAuthorizationAsync(int boardId)
    {
        var cacheKey = GetBoardAuthorizationCacheKey(boardId);
        if (_memoryCache.TryGetValue(cacheKey, out BoardAuthorization? cachedAuthorization))
        {
            return cachedAuthorization;
        }

        var boardAuthorizationData = await _context.WhiteboardBoards
            .Where(b => b.Id == boardId && !b.IsDeleted)
            .Select(b => new
            {
                b.CreatedBy,
                MemberEmails = b.WhiteboardBoardMembers
                    .Where(m => !m.IsDeleted)
                    .Select(m => new
                    {
                        m.EntraUserId,
                        m.EntraUser.Email,
                        m.EntraUser.UserPrincipalName
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (boardAuthorizationData == null)
        {
            return null;
        }

        var memberUserIds = boardAuthorizationData.MemberEmails
            .Select(m => m.EntraUserId)
            .ToHashSet();
        var memberIdentities = boardAuthorizationData.MemberEmails
            .SelectMany(m => GetIdentityCandidates(m.Email, m.UserPrincipalName))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var boardAuthorization = new BoardAuthorization(boardAuthorizationData.CreatedBy, memberUserIds, memberIdentities);

        _memoryCache.Set(
            cacheKey,
            boardAuthorization,
            new MemoryCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromMinutes(15),
                AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1)
            });

        return boardAuthorization;
    }

    private async Task<bool> IsUserAuthorizedForBoardWriteAsync(int boardId, string userEmail)
    {
        var authorization = await GetBoardAuthorizationAsync(boardId);
        if (authorization == null)
        {
            return false;
        }

        var userAccess = await ResolveUserAccessAsync(userEmail);
        var isCreator = IsIdentityMatch(authorization.CreatedBy, userAccess.Identity, userAccess.Username);
        if (isCreator)
        {
            return true;
        }
        if (userAccess.EntraUserId.HasValue && authorization.MemberUserIds.Contains(userAccess.EntraUserId.Value))
        {
            return true;
        }
        return authorization.MemberIdentities.Contains(userAccess.Identity)
            || authorization.MemberIdentities.Contains(userAccess.Username)
            || authorization.MemberIdentities.Contains($"{userAccess.Username}@");
    }

    private void InvalidateBoardAuthorizationCache(int boardId)
    {
        _memoryCache.Remove(GetBoardAuthorizationCacheKey(boardId));
    }

    private async Task<WhiteboardBoard?> GetAuthorizedBoardForWriteAsync(int boardId, string userEmail)
    {
        var isAuthorized = await IsUserAuthorizedForBoardWriteAsync(boardId, userEmail);
        if (!isAuthorized)
        {
            return null;
        }

        return await _context.WhiteboardBoards
            .FirstOrDefaultAsync(b => b.Id == boardId && !b.IsDeleted);
    }

    public async Task AddElementAsync(int boardId, WhiteboardElementViewModel element, string userEmail)
    {
        Console.WriteLine($"[DEBUG] AddElementAsync called for ID: {boardId}, User: {userEmail}");
        var board = await GetAuthorizedBoardForWriteAsync(boardId, userEmail);

        if (board == null) return;

        var elements = JsonSerializer.Deserialize<List<WhiteboardElementViewModel>>(board.ElementsJson, _jsonOptions) ?? new List<WhiteboardElementViewModel>();
        elements.Add(element);

        board.ElementsJson = JsonSerializer.Serialize(elements, _jsonOptions);
        board.ModifiedBy = userEmail;
        board.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        await _context.SaveChangesAsync();
    }

    public async Task UpdateElementAsync(int boardId, WhiteboardElementViewModel element, string userEmail)
    {
        Console.WriteLine($"[DEBUG] UpdateElementAsync called for ID: {boardId}, User: {userEmail}");
        var board = await GetAuthorizedBoardForWriteAsync(boardId, userEmail);

        if (board == null) return;

        var elements = JsonSerializer.Deserialize<List<WhiteboardElementViewModel>>(board.ElementsJson, _jsonOptions) ?? new List<WhiteboardElementViewModel>();
        var index = elements.FindIndex(e => e.Id == element.Id);
        if (index != -1)
        {
            elements[index] = element;
        }
        else
        {
            elements.Add(element);
        }

        board.ElementsJson = JsonSerializer.Serialize(elements, _jsonOptions);
        board.ModifiedBy = userEmail;
        board.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        await _context.SaveChangesAsync();
    }

    public async Task UpdateElementsAsync(int boardId, List<WhiteboardElementViewModel> elements, string userEmail)
    {
        if (elements.Count == 0) return;
        var board = await GetAuthorizedBoardForWriteAsync(boardId, userEmail);

        if (board == null) return;

        var existing = JsonSerializer.Deserialize<List<WhiteboardElementViewModel>>(board.ElementsJson, _jsonOptions) ?? new List<WhiteboardElementViewModel>();

        foreach (var element in elements)
        {
            var index = existing.FindIndex(e => e.Id == element.Id);
            if (index != -1)
            {
                existing[index] = element;
            }
            else
            {
                existing.Add(element);
            }
        }

        board.ElementsJson = JsonSerializer.Serialize(existing, _jsonOptions);
        board.ModifiedBy = userEmail;
        board.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        await _context.SaveChangesAsync();
    }

    public async Task DeleteElementAsync(int boardId, string elementId, string userEmail)
    {
        Console.WriteLine($"[DEBUG] DeleteElementAsync called for ID: {boardId}, User: {userEmail}");
        var board = await GetAuthorizedBoardForWriteAsync(boardId, userEmail);

        if (board == null) return;

        var elements = JsonSerializer.Deserialize<List<WhiteboardElementViewModel>>(board.ElementsJson, _jsonOptions) ?? new List<WhiteboardElementViewModel>();
        elements.RemoveAll(e => e.Id == elementId);

        board.ElementsJson = JsonSerializer.Serialize(elements, _jsonOptions);
        board.ModifiedBy = userEmail;
        board.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        await _context.SaveChangesAsync();
    }

    public async Task UpdateViewportAsync(int boardId, string viewportJson, string userEmail)
    {
        Console.WriteLine($"[DEBUG] UpdateViewportAsync called for ID: {boardId}, User: {userEmail}");
        var board = await GetAuthorizedBoardForWriteAsync(boardId, userEmail);

        if (board == null) return;

        board.ViewportJson = viewportJson;
        board.ModifiedBy = userEmail;
        board.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        await _context.SaveChangesAsync();
    }

    public async Task UpdateBoardNameAsync(int boardId, string name, string userEmail)
    {
        Console.WriteLine($"[DEBUG] UpdateBoardNameAsync called for ID: {boardId}, User: {userEmail}");
        var board = await GetAuthorizedBoardForWriteAsync(boardId, userEmail);

        if (board == null) return;

        board.Name = name;
        board.ModifiedBy = userEmail;
        board.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        await _context.SaveChangesAsync();
    }

    public async Task<WhiteboardMemberViewModel> AddMemberAsync(int boardId, WhiteboardMemberViewModel memberVm, string currentUserEmail)
    {
        var board = await _context.WhiteboardBoards
            .Include(b => b.WhiteboardBoardMembers).ThenInclude(m => m.EntraUser)
            .FirstOrDefaultAsync(b => b.Id == boardId && !b.IsDeleted);

        if (board == null) throw new Exception("Board not found");

        // Only Admin or Creator can add members
        bool isAdmin = board.CreatedBy == currentUserEmail ||
                       board.WhiteboardBoardMembers.Any(m => IsMemberIdentityMatch(m.EntraUser.Email, m.EntraUser.UserPrincipalName, currentUserEmail) && m.Role == "Admin" && !m.IsDeleted);

        if (!isAdmin) throw new UnauthorizedAccessException("Only admins can add members");

        var entraUser = await _entraUserService.GetOrCreateUserAsync(memberVm.User.Id, memberVm.User.Email, memberVm.User.DisplayName);

        var existingMember = board.WhiteboardBoardMembers.FirstOrDefault(m => m.EntraUserId == entraUser.Id);
        if (existingMember != null)
        {
            if (existingMember.IsDeleted)
            {
                existingMember.IsDeleted = false;
                existingMember.Role = memberVm.Role;
                existingMember.ModifiedBy = currentUserEmail;
                existingMember.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            }
            else
            {
                existingMember.Role = memberVm.Role;
                existingMember.ModifiedBy = currentUserEmail;
                existingMember.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            }
        }
        else
        {
            var newMember = new WhiteboardBoardMember
            {
                BoardId = boardId,
                EntraUserId = entraUser.Id,
                Role = memberVm.Role,
                CreatedBy = currentUserEmail,
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedBy = currentUserEmail,
                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };
            _context.WhiteboardBoardMembers.Add(newMember);
            board.WhiteboardBoardMembers.Add(newMember);
        }

        board.ModifiedBy = currentUserEmail;
        board.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        await _context.SaveChangesAsync();
        InvalidateBoardAuthorizationCache(boardId);

        // Return the mapped member
        var updatedMember = board.WhiteboardBoardMembers.First(m => m.EntraUserId == entraUser.Id);
        return new WhiteboardMemberViewModel
        {
            Id = updatedMember.Id,
            Role = updatedMember.Role,
            User = new UserInfoViewModel
            {
                Id = entraUser.EntraId,
                Email = entraUser.Email,
                DisplayName = entraUser.DisplayName,
                PhotoUrl = $"/task-tracker/users/{entraUser.EntraId}/photo"
            }
        };
    }

    public async Task RemoveMemberAsync(int boardId, string email, string currentUserEmail)
    {
        var board = await _context.WhiteboardBoards
            .Include(b => b.WhiteboardBoardMembers).ThenInclude(m => m.EntraUser)
            .FirstOrDefaultAsync(b => b.Id == boardId && !b.IsDeleted);

        if (board == null) throw new Exception("Board not found");

        // Only Admin or Creator can remove members
        bool isAdmin = board.CreatedBy == currentUserEmail ||
                       board.WhiteboardBoardMembers.Any(m => IsMemberIdentityMatch(m.EntraUser.Email, m.EntraUser.UserPrincipalName, currentUserEmail) && m.Role == "Admin" && !m.IsDeleted);

        if (!isAdmin) throw new UnauthorizedAccessException("Only admins can remove members");

        var member = board.WhiteboardBoardMembers.FirstOrDefault(m => IsMemberIdentityMatch(m.EntraUser.Email, m.EntraUser.UserPrincipalName, email) && !m.IsDeleted);
        if (member != null)
        {
            member.IsDeleted = true;
            member.ModifiedBy = currentUserEmail;
            member.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            board.ModifiedBy = currentUserEmail;
            board.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            await _context.SaveChangesAsync();
            InvalidateBoardAuthorizationCache(boardId);
        }
    }

    public async Task UpdateMemberRoleAsync(int boardId, string email, string role, string currentUserEmail)
    {
        var board = await _context.WhiteboardBoards
            .Include(b => b.WhiteboardBoardMembers).ThenInclude(m => m.EntraUser)
            .FirstOrDefaultAsync(b => b.Id == boardId && !b.IsDeleted);

        if (board == null) throw new Exception("Board not found");

        // Only Admin or Creator can update roles
        bool isAdmin = board.CreatedBy == currentUserEmail ||
                       board.WhiteboardBoardMembers.Any(m => IsMemberIdentityMatch(m.EntraUser.Email, m.EntraUser.UserPrincipalName, currentUserEmail) && m.Role == "Admin" && !m.IsDeleted);

        if (!isAdmin) throw new UnauthorizedAccessException("Only admins can update roles");

        var member = board.WhiteboardBoardMembers.FirstOrDefault(m => IsMemberIdentityMatch(m.EntraUser.Email, m.EntraUser.UserPrincipalName, email) && !m.IsDeleted);
        if (member != null)
        {
            member.Role = role;
            member.ModifiedBy = currentUserEmail;
            member.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            board.ModifiedBy = currentUserEmail;
            board.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            await _context.SaveChangesAsync();
            InvalidateBoardAuthorizationCache(boardId);
        }
    }

    private async Task<WhiteboardBoardViewModel> MapToViewModelAsync(WhiteboardBoard board, string userEmail)
    {
        var role = "User";
        if (board.CreatedBy == userEmail)
        {
            role = "Admin";
        }
        else
        {
            var member = board.WhiteboardBoardMembers.FirstOrDefault(m => IsMemberIdentityMatch(m.EntraUser.Email, m.EntraUser.UserPrincipalName, userEmail) && !m.IsDeleted);
            if (member != null)
            {
                role = member.Role;
            }
        }
        UserInfoViewModel? ownerInfo = null;
        try
        {
            var ownerEntraUser = await _context.EntraUsers
                .FirstOrDefaultAsync(u => u.Email == board.CreatedBy || u.UserPrincipalName == board.CreatedBy);

            if (ownerEntraUser == null)
            {
                var graphUsers = await _graphClient.GetUsersAsync($"onPremisesSamAccountName eq '{board.CreatedBy}'");
                var graphUser = graphUsers?.Value?.FirstOrDefault();

                if (graphUser != null)
                {
                    ownerEntraUser = await _entraUserService.GetOrCreateUserAsync(
                        graphUser.Id ?? board.CreatedBy,
                        graphUser.Mail ?? graphUser.UserPrincipalName ?? board.CreatedBy,
                        graphUser.DisplayName ?? board.CreatedBy
                    );
                }
            }

            if (ownerEntraUser != null)
            {
                ownerInfo = new UserInfoViewModel
                {
                    Id = ownerEntraUser.EntraId,
                    Email = ownerEntraUser.Email,
                    DisplayName = ownerEntraUser.DisplayName,
                    JobTitle = ownerEntraUser.JobTitle,
                    Department = ownerEntraUser.Department,
                    OfficeLocation = ownerEntraUser.OfficeLocation,
                    PhotoUrl = $"/task-tracker/users/{ownerEntraUser.EntraId}/photo"
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to resolve owner for board {BoardId} with createdBy '{CreatedBy}'", board.Id, board.CreatedBy);
        }

        return new WhiteboardBoardViewModel
        {
            Id = board.Id,
            Name = board.Name,
            ElementsJson = board.ElementsJson,
            ViewportJson = board.ViewportJson,
            CreatedBy = board.CreatedBy,
            CreatedUtc = board.CreatedUtc,
            ModifiedBy = board.ModifiedBy,
            ModifiedUtc = board.ModifiedUtc,
            IsDeleted = board.IsDeleted,
            RowVersion = board.RowVersion,
            IsOwner = IsIdentityMatch(board.CreatedBy, NormalizeIdentity(userEmail), ExtractUsername(userEmail)),
            CurrentUserRole = role,
            Owner = ownerInfo,
            Members = board.WhiteboardBoardMembers.Where(m => !m.IsDeleted).Select(m => new WhiteboardMemberViewModel
            {
                Id = m.Id,
                Role = m.Role,
                User = new UserInfoViewModel
                {
                    Id = m.EntraUser.EntraId,
                    Email = m.EntraUser.Email,
                    DisplayName = m.EntraUser.DisplayName,
                    JobTitle = m.EntraUser.JobTitle,
                    Department = m.EntraUser.Department,
                    OfficeLocation = m.EntraUser.OfficeLocation,
                    PhotoUrl = $"/task-tracker/users/{m.EntraUser.EntraId}/photo"
                }
            }).ToList()
        };
    }

    private static string NormalizeIdentity(string identity)
    {
        if (string.IsNullOrWhiteSpace(identity))
        {
            return string.Empty;
        }
        var normalized = identity.Trim();
        var slashIndex = normalized.LastIndexOf('\\');
        if (slashIndex >= 0 && slashIndex < normalized.Length - 1)
        {
            normalized = normalized[(slashIndex + 1)..];
        }
        return normalized.ToLowerInvariant();
    }

    private static string ExtractUsername(string identity)
    {
        var normalized = NormalizeIdentity(identity);
        var atIndex = normalized.IndexOf('@');
        if (atIndex > 0)
        {
            return normalized[..atIndex];
        }
        return normalized;
    }

    private static bool IsIdentityMatch(string candidate, string identity, string username)
    {
        var normalizedCandidate = NormalizeIdentity(candidate);
        return normalizedCandidate == identity ||
               normalizedCandidate == username ||
               normalizedCandidate.StartsWith($"{username}@");
    }

    private static IEnumerable<string> GetIdentityCandidates(string? email, string? userPrincipalName)
    {
        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(email))
        {
            var normalizedEmail = NormalizeIdentity(email);
            candidates.Add(normalizedEmail);
            candidates.Add(ExtractUsername(normalizedEmail));
        }
        if (!string.IsNullOrWhiteSpace(userPrincipalName))
        {
            var normalizedUpn = NormalizeIdentity(userPrincipalName);
            candidates.Add(normalizedUpn);
            candidates.Add(ExtractUsername(normalizedUpn));
        }
        return candidates;
    }

    private static bool IsMemberIdentityMatch(string? email, string? userPrincipalName, string identity)
    {
        var normalizedIdentity = NormalizeIdentity(identity);
        var username = ExtractUsername(normalizedIdentity);
        return GetIdentityCandidates(email, userPrincipalName).Any(candidate =>
            candidate.Equals(normalizedIdentity, StringComparison.OrdinalIgnoreCase) ||
            candidate.Equals(username, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<ResolvedUserAccess> ResolveUserAccessAsync(string userIdentity)
    {
        var normalizedIdentity = NormalizeIdentity(userIdentity);
        var username = ExtractUsername(normalizedIdentity);
        var matchedEntraUserId = await _context.EntraUsers
            .Where(u => !u.IsDeleted && (
                u.Email.ToLower() == normalizedIdentity ||
                (u.UserPrincipalName != null && u.UserPrincipalName.ToLower() == normalizedIdentity) ||
                u.EntraId.ToLower() == normalizedIdentity ||
                u.Email.ToLower().StartsWith(username + "@") ||
                (u.UserPrincipalName != null && u.UserPrincipalName.ToLower().StartsWith(username + "@"))
            ))
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync();
        return new ResolvedUserAccess(normalizedIdentity, username, matchedEntraUserId);
    }
}
