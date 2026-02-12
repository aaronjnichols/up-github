using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using UnifiedPlatform.Common.Results;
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
        public async Task<Result<IEnumerable<string>>> GetSecurityGroupsAsync(string moduleCode, string roleType)
        {
            var cacheKey = $"{CacheKeyPrefix}{moduleCode}_{roleType}";

            if (_cache.TryGetValue(cacheKey, out string? cachedGroup) && !string.IsNullOrEmpty(cachedGroup))
            {
                return Result.Success(cachedGroup.Split("|").AsEnumerable());
            }

            var securityGroupsResult = await GetAllSecurityGroupsAsync();
            if (securityGroupsResult.IsFailure)
                return Result.Failure<IEnumerable<string>>(securityGroupsResult.Error);

            var securityGroupCollections = securityGroupsResult.Value
                .Where(x => x.ModuleCode == moduleCode && x.RoleType == roleType && x.IsEnabled)
                .Select(x => x.SecurityGroup);

            var securityGroups = securityGroupCollections.SelectMany(x => x.Split("|"));

            if (!securityGroups.Any())
            {
                securityGroups = GetFallbackFromConfig(moduleCode, roleType);
            }

            if (securityGroups.Any())
            {
                _cache.Set(cacheKey, securityGroups, CacheExpiration);
            }
            else
            {
                securityGroups = new[] { "AHI\\Portal - Developers" };
            }

            return Result.Success(securityGroups);
        }

        private UnifiedPlatformDataContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
                .UseSqlServer(_connectionString)
                .Options;

            return new UnifiedPlatformDataContext(options);
        }

        private IEnumerable<string> GetFallbackFromConfig(string moduleCode, string roleType)
        {
            var configKey = roleType == "Admin"
                ? $"{moduleCode}:AdminGroup"
                : $"{moduleCode}:UserGroup";

            return _config[configKey]?.Split("|").AsEnumerable() ?? Enumerable.Empty<string>();
        }

        /// <inheritdoc />
        public void InvalidateCache()
        {
            _cache.Remove(AllGroupsCacheKey);
        }

        /// <inheritdoc />
        public async Task<Result<List<ModuleSecurityGroupDto>>> GetAllSecurityGroupsAsync()
        {
            if (_cache.TryGetValue(AllGroupsCacheKey, out List<ModuleSecurityGroupDto>? cachedGroups) && cachedGroups is not null)
            {
                return Result.Success(cachedGroups);
            }

            await using var dbContext = CreateDbContext();

            var groups = await dbContext.ModuleSecurityGroups
                .AsNoTracking()
                .Where(x => !x.IsDeleted)
                .OrderBy(x => x.ModuleCode)
                .ThenBy(x => x.RoleType)
                .Select(MapToDtoExpression)
                .ToListAsync();

            if (groups.Count != 0)
            {
                _cache.Set(AllGroupsCacheKey, groups, CacheExpiration);
            }

            return Result.Success(groups);
        }

        /// <inheritdoc />
        public async Task<Result<ModuleSecurityGroupDto>> GetSecurityGroupByIdAsync(int id)
        {
            await using var dbContext = CreateDbContext();

            var group = await dbContext.ModuleSecurityGroups
                .AsNoTracking()
                .Where(x => x.Id == id && !x.IsDeleted)
                .Select(MapToDtoExpression)
                .FirstOrDefaultAsync();

            if (group is null)
                return Result.Failure<ModuleSecurityGroupDto>(Error.NotFound("ModuleSecurityGroup", id));

            return Result.Success(group);
        }

        /// <inheritdoc />
        public async Task<Result<ModuleSecurityGroupDto>> CreateSecurityGroupAsync(ModuleSecurityGroupSubmission submission, string user)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            await using var dbContext = CreateDbContext();

            var moduleSecurityGroup = await dbContext.ModuleSecurityGroups
                .Where(x => x.ModuleCode == submission.ModuleCode && x.RoleType == submission.RoleType && x.GroupType == submission.GroupType)
                .FirstOrDefaultAsync();

            if (moduleSecurityGroup is not null)
            {
                moduleSecurityGroup.IsDeleted = false;
                moduleSecurityGroup.SecurityGroup = submission.SecurityGroup;
                moduleSecurityGroup.Description = submission.Description;
                moduleSecurityGroup.IsEnabled = submission.IsEnabled;
                moduleSecurityGroup.EntraGroupId = submission.EntraGroupId;
            }
            else
            {
                moduleSecurityGroup = new ModuleSecurityGroup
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
            }

            await dbContext.SaveChangesAsync();

            InvalidateCacheForModule(submission.ModuleCode, submission.RoleType);

            var result = new ModuleSecurityGroupDto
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

            return Result.Success(result);
        }

        /// <inheritdoc />
        public async Task<Result> UpdateSecurityGroupAsync(int id, ModuleSecurityGroupSubmission submission, string user)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            await using var dbContext = CreateDbContext();

            var moduleSecurityGroup = await dbContext.ModuleSecurityGroups
                .Where(x => x.Id == id && !x.IsDeleted)
                .FirstOrDefaultAsync();

            if (moduleSecurityGroup is null)
                return Result.Failure(Error.NotFound("ModuleSecurityGroup", id));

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

            return Result.Success();
        }

        /// <inheritdoc />
        public async Task<Result> DeleteSecurityGroupAsync(int id, string user)
        {
            await using var dbContext = CreateDbContext();

            var moduleSecurityGroup = await dbContext.ModuleSecurityGroups
                .Where(x => x.Id == id && !x.IsDeleted)
                .FirstOrDefaultAsync();

            if (moduleSecurityGroup is null)
                return Result.Failure(Error.NotFound("ModuleSecurityGroup", id));

            moduleSecurityGroup.IsDeleted = true;
            moduleSecurityGroup.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            moduleSecurityGroup.ModifiedBy = user;

            await dbContext.SaveChangesAsync();
            InvalidateCacheForModule(moduleSecurityGroup.ModuleCode, moduleSecurityGroup.RoleType);

            return Result.Success();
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
