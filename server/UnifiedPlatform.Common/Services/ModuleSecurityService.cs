using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;

namespace UnifiedPlatform.Common.Services
{
    public class ModuleSecurityService : IModuleSecurityService
    {
        private readonly string _connectionString;
        private readonly IMemoryCache _cache;
        private readonly IConfiguration _config;
        private const string CacheKeyPrefix = "ModuleSecurity_";
        private const string AllGroupsCacheKey = "ModuleSecurity_All";
        private static readonly TimeSpan CacheExpiration = TimeSpan.FromMinutes(15);

        public ModuleSecurityService(
            IConfigurationService configurationService,
            IMemoryCache cache,
            IConfiguration config)
        {
            _connectionString = configurationService.UnifiedPlatformConnectionString;
            _cache = cache;
            _config = config;
        }

        /// <inheritdoc />
        public async Task<string> GetSecurityGroupAsync(string moduleCode, string roleType)
        {
            var cacheKey = $"{CacheKeyPrefix}{moduleCode}_{roleType}";

            if (_cache.TryGetValue(cacheKey, out string? cachedGroup) && !string.IsNullOrEmpty(cachedGroup))
            {
                return cachedGroup;
            }

            //var securityGroup = await LoadFromDatabaseAsync(moduleCode, roleType);
            var securityGroups = await GetAllSecurityGroupsAsync();
            var securityGroup = securityGroups
                .Where(x => x.ModuleCode == moduleCode && x.RoleType == roleType && x.IsEnabled)
                .Select(x => x.SecurityGroup)
                .FirstOrDefault();

            if (string.IsNullOrEmpty(securityGroup))
            {
                securityGroup = GetFallbackFromConfig(moduleCode, roleType);
            }

            if (!string.IsNullOrEmpty(securityGroup))
            {
                _cache.Set(cacheKey, securityGroup, CacheExpiration);
            }

            return securityGroup ?? "AHI\\Portal - Developers";
        }

        private UnifiedPlatformDataContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
                .UseSqlServer(_connectionString)
                .Options;

            return new UnifiedPlatformDataContext(options);
        }

        private string? GetFallbackFromConfig(string moduleCode, string roleType)
        {
            var configKey = roleType == "Admin"
                ? $"{moduleCode}:AdminGroup"
                : $"{moduleCode}:UserGroup";

            return _config[configKey];
        }

        /// <inheritdoc />
        public void InvalidateCache()
        {
            _cache.Remove(AllGroupsCacheKey);
        }

        /// <inheritdoc />
        public async Task<List<ModuleSecurityGroupDto>> GetAllSecurityGroupsAsync()
        {
            if (_cache.TryGetValue(AllGroupsCacheKey, out List<ModuleSecurityGroupDto>? cachedGroups) && cachedGroups != null)
            {
                return cachedGroups;
            }

            await using var dbContext = CreateDbContext();

            var groups = await dbContext.ModuleSecurityGroups
                .AsNoTracking()
                .Where(x => !x.IsDeleted)
                .OrderBy(x => x.ModuleCode)
                .ThenBy(x => x.RoleType)
                .Select(MapToDtoExpression)
                .ToListAsync();

            if (groups.Any())
            {
                _cache.Set(AllGroupsCacheKey, groups, CacheExpiration);
            }

            return groups;
        }

        /// <inheritdoc />
        public async Task<ModuleSecurityGroupDto?> GetSecurityGroupByIdAsync(int id)
        {
            await using var dbContext = CreateDbContext();

            return await dbContext.ModuleSecurityGroups
                .AsNoTracking()
                .Where(x => x.Id == id && !x.IsDeleted)
                .Select(MapToDtoExpression)
                .FirstOrDefaultAsync();
        }

        /// <inheritdoc />
        public async Task<ModuleSecurityGroupDto> CreateSecurityGroupAsync(ModuleSecurityGroupSubmission submission, string user)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            await using var dbContext = CreateDbContext();

            var moduleSecurityGroup = new ModuleSecurityGroup
            {
                ModuleCode = submission.ModuleCode,
                RoleType = submission.RoleType,
                SecurityGroup = submission.SecurityGroup,
                Description = submission.Description,
                GroupType = submission.GroupType,
                EntraGroupId = submission.EntraGroupId,
                IsEnabled = submission.IsEnabled
            };

            dbContext.ModuleSecurityGroups.Add(moduleSecurityGroup);
            await dbContext.SaveChangesAsync();

            InvalidateCacheForModule(submission.ModuleCode, submission.RoleType);

            return new ModuleSecurityGroupDto
            {
                Id = moduleSecurityGroup.Id,
                ModuleCode = submission.ModuleCode,
                RoleType = submission.RoleType,
                SecurityGroup = submission.SecurityGroup,
                Description = submission.Description,
                GroupType = submission.GroupType,
                EntraGroupId = submission.EntraGroupId,
                IsEnabled = submission.IsEnabled,
                CreatedUtc = moduleSecurityGroup.CreatedUtc,
                CreatedBy = moduleSecurityGroup.CreatedBy,
                ModifiedUtc = moduleSecurityGroup.ModifiedUtc,
                ModifiedBy = moduleSecurityGroup.ModifiedBy
            };
        }

        /// <inheritdoc />
        public async Task UpdateSecurityGroupAsync(int id, ModuleSecurityGroupSubmission submission, string user)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            await using var dbContext = CreateDbContext();

            var moduleSecurityGroup = await dbContext.ModuleSecurityGroups
                .Where(x => x.Id == id && !x.IsDeleted)
                .FirstOrDefaultAsync();

            if (moduleSecurityGroup == null)
                return;

            moduleSecurityGroup.ModuleCode = submission.ModuleCode;
            moduleSecurityGroup.RoleType = submission.RoleType;
            moduleSecurityGroup.SecurityGroup = submission.SecurityGroup;
            moduleSecurityGroup.Description = submission.Description;
            moduleSecurityGroup.GroupType = submission.GroupType;
            moduleSecurityGroup.EntraGroupId = submission.EntraGroupId;
            moduleSecurityGroup.IsEnabled = submission.IsEnabled;
            moduleSecurityGroup.ModifiedUtc = now;
            moduleSecurityGroup.ModifiedBy = user;

            await dbContext.SaveChangesAsync();

            InvalidateCacheForModule(submission.ModuleCode, submission.RoleType);
        }

        /// <inheritdoc />
        public async Task DeleteSecurityGroupAsync(int id, string user)
        {
            await using var dbContext = CreateDbContext();

            var moduleSecurityGroup = await dbContext.ModuleSecurityGroups
                .Where(x => x.Id == id && !x.IsDeleted)
                .FirstOrDefaultAsync();

            if (moduleSecurityGroup == null)
                return;

            moduleSecurityGroup.IsDeleted = true;
            moduleSecurityGroup.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            moduleSecurityGroup.ModifiedBy = user;

            await dbContext.SaveChangesAsync();
            InvalidateCacheForModule(moduleSecurityGroup.ModuleCode, moduleSecurityGroup.RoleType);
        }

        private static readonly Expression<Func<ModuleSecurityGroup, ModuleSecurityGroupDto>> MapToDtoExpression = x => new ModuleSecurityGroupDto
        {
            Id = x.Id,
            ModuleCode = x.ModuleCode,
            RoleType = x.RoleType,
            SecurityGroup = x.SecurityGroup,
            Description = x.Description,
            GroupType = x.GroupType,
            EntraGroupId = x.EntraGroupId,
            IsEnabled = x.IsEnabled,
            CreatedUtc = x.CreatedUtc,
            CreatedBy = x.CreatedBy,
            ModifiedUtc = x.ModifiedUtc,
            ModifiedBy = x.ModifiedBy
        };

        private void InvalidateCacheForModule(string moduleCode, string roleType)
        {
            var cacheKey = $"{CacheKeyPrefix}{moduleCode}_{roleType}";
            _cache.Remove(cacheKey);
            _cache.Remove(AllGroupsCacheKey);
        }
    }
}
