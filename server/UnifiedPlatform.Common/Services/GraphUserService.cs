using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Graph.Models;
using Microsoft.Graph.Models.ODataErrors;
using Microsoft.Graph.Users.Item.CheckMemberGroups;
using UnifiedPlatform.Common.Models;

namespace UnifiedPlatform.Common.Services

{
    public class GraphUserService : IUserService
    {
        private readonly IGraphServiceClientWrapper _graphClientWrapper;
        private readonly IMemoryCache _cache;
        private readonly ILogger<GraphUserService> _logger;
        private readonly TimeSpan _cacheDuration = TimeSpan.FromMinutes(15);
        private const string GroupMembershipCachePrefix = "entra_group_member_";
        private const string UserIdCachePrefix = "entra_user_id_";
        private const string UserGroupMembershipsCachePrefix = "entra_user_memberships_";
        private const string UserDetailsCachePrefix = "entra_user_details_";

        public GraphUserService(
            IGraphServiceClientWrapper graphServiceClientWrapper,
            IMemoryCache cache,
            ILogger<GraphUserService> logger
        )
        {
            _graphClientWrapper = graphServiceClientWrapper;
            _cache = cache;
            _logger = logger;
        }

        private static string SanitizeODataValue(string value)
        {
            return value.Replace("'", "''");
        }

        public async Task<string?> GetUserIdAsync(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Username cannot be null or empty.", nameof(username));

            string cacheKey = $"{UserIdCachePrefix}{username}";

            if (_cache.TryGetValue(cacheKey, out string? cachedId))
                return cachedId;

            var sanitizedValue = SanitizeODataValue(username);
            var filter = $"onPremisesSamAccountName eq '{sanitizedValue}' or mail eq '{sanitizedValue}' or userPrincipalName eq '{sanitizedValue}'";
            UserCollectionResponse? matchingUsers = await _graphClientWrapper.GetUsersAsync(filter);

            if (matchingUsers?.Value == null || matchingUsers.Value.Count == 0)
                return null;

            string? userId = matchingUsers.Value[0].Id;
            _cache.Set(cacheKey, userId, _cacheDuration);
            return userId;
        }

        public async Task<UserDetails?> GetUserDetailsAsync(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Username cannot be null or empty.", nameof(username));

            var cacheKey = $"{UserDetailsCachePrefix}{username}";

            if (_cache.TryGetValue(cacheKey, out UserDetails? cachedDetails))
                return cachedDetails;

            var sanitizedValue = SanitizeODataValue(username);
            var filter = $"onPremisesSamAccountName eq '{sanitizedValue}' or mail eq '{sanitizedValue}' or userPrincipalName eq '{sanitizedValue}'";
            UserCollectionResponse? matchingUsers = await _graphClientWrapper.GetUsersAsync(filter);

            if (matchingUsers?.Value == null || matchingUsers.Value.Count == 0)
                return null;

            var user = matchingUsers.Value.FirstOrDefault();
            if (user == null || string.IsNullOrEmpty(user.UserPrincipalName) || string.IsNullOrEmpty(user.DisplayName))
                return null;

            var result = new UserDetails(user.UserPrincipalName, user.DisplayName);
            _cache.Set(cacheKey, result, _cacheDuration);
            return result;
        }


        public async Task<bool> IsUserInGroupAsync(string userPrincipalName, Guid groupId)
        {
            if (string.IsNullOrWhiteSpace(userPrincipalName))
                throw new ArgumentException("User principal name cannot be null or empty.", nameof(userPrincipalName));

            string cacheKey = $"{GroupMembershipCachePrefix}{userPrincipalName}_{groupId:N}";

            if (_cache.TryGetValue(cacheKey, out bool cachedResult))
                return cachedResult;

            bool result = await CheckGroupMembershipAsync(userPrincipalName, groupId);

            _cache.Set(cacheKey, result, _cacheDuration);

            return result;
        }

        public async Task<List<Guid>> GetUserGroupMembershipsAsync(string userPrincipalName)
        {
            if (string.IsNullOrWhiteSpace(userPrincipalName))
                throw new ArgumentException("User principal name cannot be null or empty.", nameof(userPrincipalName));

            string cacheKey = $"{UserGroupMembershipsCachePrefix}{userPrincipalName}";

            if (_cache.TryGetValue(cacheKey, out List<Guid>? cachedGroups))
                return cachedGroups!;

            string? userId = await GetUserIdAsync(userPrincipalName);
            if (string.IsNullOrEmpty(userId))
                return [];

            var groupIds = new List<Guid>();
            var memberOfResponse = await _graphClientWrapper.GetUserMemberOfAsync(userId);

            if (memberOfResponse?.Value == null)
                return groupIds;

            foreach (var member in memberOfResponse.Value)
            {
                if (Guid.TryParse(member.Id, out var groupId))
                {
                    groupIds.Add(groupId);
                }
            }

            var nextLink = memberOfResponse.OdataNextLink;
            while (!string.IsNullOrEmpty(nextLink))
            {
                var nextPage = await _graphClientWrapper.GetUserMemberOfNextPageAsync(userId, nextLink);
                if (nextPage?.Value == null)
                    break;

                foreach (var member in nextPage.Value)
                {
                    if (Guid.TryParse(member.Id, out var groupId))
                    {
                        groupIds.Add(groupId);
                    }
                }

                nextLink = nextPage.OdataNextLink;
            }

            _cache.Set(cacheKey, groupIds, _cacheDuration);
            return groupIds;
        }

        private async Task<bool> CheckGroupMembershipAsync(string userPrincipalName, Guid groupId)
        {
            try
            {
                string? userId = await GetUserIdAsync(userPrincipalName);

                if (string.IsNullOrEmpty(userId))
                    return false;

                var requestBody = new CheckMemberGroupsPostRequestBody
                {
                    GroupIds = [groupId.ToString()]
                };

                var result = await _graphClientWrapper.CheckMemberGroupsAsync(userId, requestBody);

                return result?.Value?.Contains(groupId.ToString()) ?? false;
            }
            catch (ODataError ex)
            {
                _logger.LogError(ex, "Graph API error checking group membership for user {UserPrincipalName} in group {GroupId}", userPrincipalName, groupId);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error checking group membership for user {UserPrincipalName} in group {GroupId}", userPrincipalName, groupId);
                throw;
            }
        }
    }
}
