using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules;

namespace UnifiedPlatform.WebApi.Services;

public class ClaimsService : IClaimsService
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IEnumerable<IModule> _modules;
    private readonly IModuleSecurityService _moduleSecurityService;
    private readonly IUserService _userService;
    private readonly IMemoryCache _cache;
    private readonly ILogger<ClaimsService> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(3);
    private const string ClaimsCachePrefix = "user_claims_";
    private static CancellationTokenSource _resetTokenSource = new();
    private static readonly object _lock = new();

    public ClaimsService(
        ICurrentUserService currentUserService,
        IEnumerable<IModule> modules,
        IModuleSecurityService moduleSecurityService,
        IUserService userService,
        IMemoryCache cache,
        ILogger<ClaimsService> logger,
        IHttpContextAccessor httpContextAccessor)
    {
        _currentUserService = currentUserService;
        _modules = modules;
        _moduleSecurityService = moduleSecurityService;
        _userService = userService;
        _cache = cache;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<List<string>> GetClaimsForUserAsync(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return [];

        var cacheKey = $"{ClaimsCachePrefix}{username.ToLowerInvariant()}";

        if (_cache.TryGetValue(cacheKey, out List<string>? cachedClaims) && cachedClaims != null)
        {
            _logger.LogDebug("Claims cache hit for user {Username}", username);
            return cachedClaims;
        }

        _logger.LogDebug("Claims cache miss for user {Username}, calculating...", username);

        var claims = await CalculateClaimsAsync(username);

        CancellationToken resetToken;
        lock (_lock)
        {
            resetToken = _resetTokenSource.Token;
        }

        _cache.Set(cacheKey, claims, new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(CacheDuration)
            .AddExpirationToken(new CancellationChangeToken(resetToken)));

        return claims;
    }

    private async Task<List<string>> CalculateClaimsAsync(string username)
    {
        var claims = new List<string>();

        // Fetch all Entra group memberships and security groups in parallel optimization
        var entraGroupIdsTask = _userService.GetUserGroupMembershipsAsync(username);
        var securityGroupsTask = _moduleSecurityService.GetAllSecurityGroupsAsync();

        await Task.WhenAll(entraGroupIdsTask, securityGroupsTask);

        var entraGroupIdSet = (await entraGroupIdsTask).ToHashSet();
        var securityGroupsResult = await securityGroupsTask;

        if (securityGroupsResult.IsFailure)
        {
            _logger.LogWarning("Failed to retrieve security groups: {Error}", securityGroupsResult.Error.Description);
            return claims;
        }

        var allSecurityGroups = securityGroupsResult.Value;

        // Group security groups by module and role for efficient lookup
        var securityGroupsLookup = allSecurityGroups
            .Where(g => g.IsEnabled)
            .ToLookup(g => (g.ModuleCode, g.RoleType));

        foreach (var module in _modules)
        {
            foreach (var roleType in module.RoleTypes)
            {
                var roleSecurityGroups = securityGroupsLookup[(module.ModuleCode, roleType.Name)].ToList();

                var isAuthorized = await CheckMembershipForRole(
                    username,
                    roleSecurityGroups,
                    entraGroupIdSet);

                if (isAuthorized)
                {
                    claims.Add(roleType.ToClaimName(module.ModuleCode));
                }
            }
        }

        return claims.OrderBy(x => x).ToList();
    }

    private async Task<bool> CheckMembershipForRole(
        string username,
        List<ModuleSecurityGroupDto> securityGroups,
        HashSet<Guid> userEntraGroupIds)
    {
        var currentUser = _httpContextAccessor.HttpContext?.User;

        foreach (var securityGroup in securityGroups)
        {
            if (securityGroup.GroupType == "AD")
            {
                if (currentUser != null && !string.IsNullOrWhiteSpace(securityGroup.SecurityGroup))
                {
                    var splitSecurityGroups = securityGroup.SecurityGroup.Split('|', StringSplitOptions.TrimEntries);
                    var isAuthorized = await _currentUserService.IsInAnySecurityGroup(splitSecurityGroups);

                    if (isAuthorized) return true;
                }
                continue;
            }

            if (securityGroup.GroupType == "EntraDynamic" && securityGroup.EntraGroupId.HasValue)
            {
                if (userEntraGroupIds.Contains(securityGroup.EntraGroupId.Value))
                {
                    return true;
                }
            }
        }

        return false;
    }

    public void InvalidateCache(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return;

        var cacheKey = $"{ClaimsCachePrefix}{username.ToLowerInvariant()}";
        _cache.Remove(cacheKey);
        _logger.LogInformation("Invalidated claims cache for user {Username}", username);
    }

    public void InvalidateAllCache()
    {
        CancellationTokenSource oldTokenSource;
        lock (_lock)
        {
            oldTokenSource = _resetTokenSource;
            _resetTokenSource = new CancellationTokenSource();
        }

        oldTokenSource.Cancel();
        try
        {
            oldTokenSource.Dispose();
        }
        catch (ObjectDisposedException)
        {
            // Already disposed
        }

        _logger.LogInformation("Invalidated all claims cache entries via token cancellation");
    }

    public async Task<bool> HasClaimAsync(string username, string claimValue)
    {
        var claims = await GetClaimsForUserAsync(username);
        return claims.Any(c => c.Equals(claimValue, StringComparison.OrdinalIgnoreCase));
    }
}
