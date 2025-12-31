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

        public async Task<string> GetSecurityGroupAsync(string moduleCode, string roleType)
        {
            var cacheKey = $"{CacheKeyPrefix}{moduleCode}_{roleType}";

            if (_cache.TryGetValue(cacheKey, out string? cachedGroup) && !string.IsNullOrEmpty(cachedGroup))
            {
                return cachedGroup;
            }

            var securityGroup = await LoadFromDatabaseAsync(moduleCode, roleType);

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

        public async Task<List<ModuleSecurityGroupDto>> GetSecurityGroupsForModuleRoleAsync(string moduleCode, string roleType)
        {
            await using var dbContext = CreateDbContext();

            return await dbContext.ModuleSecurityGroups
                .AsNoTracking()
                .Where(x => x.ModuleCode == moduleCode && x.RoleType == roleType && x.IsEnabled && !x.IsDeleted)
                .OrderBy(x => x.GroupType)
                .Select(MapToDtoExpression)
                .ToListAsync();
        }

        private UnifiedPlatformDataContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
                .UseSqlServer(_connectionString)
                .Options;

            return new UnifiedPlatformDataContext(options);
        }

        private async Task<string?> LoadFromDatabaseAsync(string moduleCode, string roleType)
        {
            await using var dbContext = CreateDbContext();

            return await dbContext.ModuleSecurityGroups
                .AsNoTracking()
                .Where(x => x.ModuleCode == moduleCode && x.RoleType == roleType && x.IsEnabled && !x.IsDeleted)
                .Select(x => x.SecurityGroup)
                .FirstOrDefaultAsync();
        }

        private string? GetFallbackFromConfig(string moduleCode, string roleType)
        {
            var configKey = roleType == "Admin"
                ? $"{moduleCode}:AdminGroup"
                : $"{moduleCode}:UserGroup";

            return _config[configKey];
        }

        public void InvalidateCache()
        {
            // Cache invalidation handled via time-based expiration
            // For pattern-based removal, consider using CancellationTokenSource in future
        }

        public async Task<List<ModuleSecurityGroupDto>> GetAllSecurityGroupsAsync()
        {
            await using var dbContext = CreateDbContext();

            return await dbContext.ModuleSecurityGroups
                .AsNoTracking()
                .Where(x => !x.IsDeleted)
                .OrderBy(x => x.ModuleCode)
                .ThenBy(x => x.RoleType)
                .Select(MapToDtoExpression)
                .ToListAsync();
        }

        public async Task<ModuleSecurityGroupDto?> GetSecurityGroupByIdAsync(int id)
        {
            await using var dbContext = CreateDbContext();

            return await dbContext.ModuleSecurityGroups
                .AsNoTracking()
                .Where(x => x.Id == id && !x.IsDeleted)
                .Select(MapToDtoExpression)
                .FirstOrDefaultAsync();
        }

        public async Task<ModuleSecurityGroupDto> CreateSecurityGroupAsync(ModuleSecurityGroupSubmission submission, string user)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            await using var dbContext = CreateDbContext();

            var entity = new ModuleSecurityGroup
            {
                ModuleCode = submission.ModuleCode,
                RoleType = submission.RoleType,
                SecurityGroup = submission.SecurityGroup,
                Description = submission.Description,
                GroupType = submission.GroupType,
                EntraGroupId = submission.EntraGroupId,
                IsEnabled = submission.IsEnabled,
                IsDeleted = false,
                CreatedUtc = now,
                CreatedBy = user,
                ModifiedUtc = now,
                ModifiedBy = user
            };

            dbContext.ModuleSecurityGroups.Add(entity);
            await dbContext.SaveChangesAsync();

            InvalidateCacheForModule(submission.ModuleCode, submission.RoleType);

            return new ModuleSecurityGroupDto
            {
                Id = entity.Id,
                ModuleCode = submission.ModuleCode,
                RoleType = submission.RoleType,
                SecurityGroup = submission.SecurityGroup,
                Description = submission.Description,
                GroupType = submission.GroupType,
                EntraGroupId = submission.EntraGroupId,
                IsEnabled = submission.IsEnabled,
                CreatedUtc = now,
                CreatedBy = user,
                ModifiedUtc = now,
                ModifiedBy = user
            };
        }

        public async Task UpdateSecurityGroupAsync(int id, ModuleSecurityGroupSubmission submission, string user)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            await using var dbContext = CreateDbContext();

            var entity = await dbContext.ModuleSecurityGroups
                .Where(x => x.Id == id && !x.IsDeleted)
                .FirstOrDefaultAsync();

            if (entity == null)
            {
                return;
            }

            entity.ModuleCode = submission.ModuleCode;
            entity.RoleType = submission.RoleType;
            entity.SecurityGroup = submission.SecurityGroup;
            entity.Description = submission.Description;
            entity.GroupType = submission.GroupType;
            entity.EntraGroupId = submission.EntraGroupId;
            entity.IsEnabled = submission.IsEnabled;
            entity.ModifiedUtc = now;
            entity.ModifiedBy = user;

            await dbContext.SaveChangesAsync();

            InvalidateCacheForModule(submission.ModuleCode, submission.RoleType);
        }

        public async Task DeleteSecurityGroupAsync(int id, string user)
        {
            await using var dbContext = CreateDbContext();

            var entity = await dbContext.ModuleSecurityGroups
                .Where(x => x.Id == id && !x.IsDeleted)
                .FirstOrDefaultAsync();

            if (entity == null)
            {
                return;
            }

            entity.IsDeleted = true;
            entity.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            entity.ModifiedBy = user;

            await dbContext.SaveChangesAsync();
            InvalidateCacheForModule(entity.ModuleCode, entity.RoleType);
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
        }
    }
}
