using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Models.NewProjects;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.WebApi.Modules.NewProjects.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.NewProjects.Services
{
    public class EmailSubscriptionService : IEmailSubscriptionService
    {
        private const string ModuleCode = "NewProjects";
        private const string ProjectsChargeType = "R";
        private const string ProposalsChargeType = "P";
        private const string ProjectsSubject = "New Signed Projects";
        private const string ProposalsSubject = "New Proposals";
        private static readonly JsonSerializerOptions CaseInsensitiveJsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly IUserService _userService;

        public EmailSubscriptionService(UnifiedPlatformDataContext dbContext, IUserService userService)
        {
            _dbContext = dbContext;
            _userService = userService;
        }

        public async Task<List<EmailSubscriptionViewModel>> GetUserSubscriptionsAsync(string username)
        {
            var subscriptions = await _dbContext.EmailSubscriptions
                .Where(s => s.SubscriberUsername == username && s.ModuleCode == ModuleCode && !s.IsDeleted)
                .OrderByDescending(s => s.ModifiedUtc)
                .ToListAsync();

            return subscriptions
                .Select(MapToViewModel)
                .ToList();
        }

        public async Task<EmailSubscriptionViewModel?> GetByIdAsync(int id, string username)
        {
            var subscription = await _dbContext.EmailSubscriptions.FirstOrDefaultAsync(s =>
                s.Id == id &&
                s.SubscriberUsername == username &&
                s.ModuleCode == ModuleCode &&
                !s.IsDeleted);

            if (subscription == null)
            {
                return null;
            }

            return MapToViewModel(subscription);
        }

        public async Task<EmailSubscriptionViewModel> CreateAsync(CreateEmailSubscriptionRequest request, string username)
        {
            ValidateRequest(request.FilterConfig, request.TimeZoneId, request.RollingWindowDays);

            var userDetails = await ResolveUserDetailsAsync(username);
            if (userDetails == null)
            {
                throw new InvalidOperationException("Unable to retrieve user details");
            }

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var nextExecution = ScheduleCalculator.CalculateNextExecutionUtc(
                JsonSerializer.Serialize(request.Schedule),
                request.TimeZoneId,
                now);

            if (!nextExecution.HasValue)
            {
                throw new InvalidOperationException("Unable to calculate next execution time for the provided schedule and timezone");
            }

            var chargeType = GetRequestedChargeType(request.FilterConfig);
            var filterConfigJson = BuildFilterConfigWithChargeType(
                request.FilterConfig,
                chargeType);
            var scheduleConfigJson = JsonSerializer.Serialize(request.Schedule);

            var subscription = new EmailSubscription
            {
                ModuleCode = ModuleCode,
                SubscriberUsername = username,
                SubscriberEmail = userDetails.Email ?? "",
                SubscriberDisplayName = userDetails.DisplayName ?? username,
                Subject = GetSubjectForChargeType(chargeType),
                FilterConfigJson = filterConfigJson,
                ScheduleConfigJson = scheduleConfigJson,
                TimeZoneId = request.TimeZoneId,
                RollingWindowDays = request.RollingWindowDays,
                IsActive = true,
                NextExecutionUtc = nextExecution.Value,
                CreatedUtc = now,
                CreatedBy = username,
                ModifiedUtc = now,
                ModifiedBy = username,
                IsDeleted = false,
                ConsecutiveFailures = 0
            };

            _dbContext.EmailSubscriptions.Add(subscription);
            await _dbContext.SaveChangesAsync();

            return MapToViewModel(subscription);
        }

        public async Task<EmailSubscriptionViewModel> UpdateAsync(int id, UpdateEmailSubscriptionRequest request, string username)
        {
            ValidateRequest(request.FilterConfig, request.TimeZoneId, request.RollingWindowDays);

            var subscription = await _dbContext.EmailSubscriptions.FirstOrDefaultAsync(s =>
                s.Id == id &&
                s.SubscriberUsername == username &&
                s.ModuleCode == ModuleCode &&
                !s.IsDeleted);

            if (subscription == null)
            {
                throw new InvalidOperationException("Subscription not found");
            }

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var nextExecution = ScheduleCalculator.CalculateNextExecutionUtc(
                JsonSerializer.Serialize(request.Schedule),
                request.TimeZoneId,
                now);

            if (!nextExecution.HasValue)
            {
                throw new InvalidOperationException("Unable to calculate next execution time for the provided schedule and timezone");
            }

            var scheduleConfigJson = JsonSerializer.Serialize(request.Schedule);
            var chargeType = GetSubscriptionChargeType(subscription);
            subscription.Subject = GetSubjectForChargeType(chargeType);
            subscription.FilterConfigJson = BuildFilterConfigWithChargeType(request.FilterConfig, chargeType);
            subscription.ScheduleConfigJson = scheduleConfigJson;
            subscription.TimeZoneId = request.TimeZoneId;
            subscription.RollingWindowDays = request.RollingWindowDays;
            subscription.IsActive = request.IsActive;
            subscription.NextExecutionUtc = nextExecution.Value;
            subscription.ModifiedUtc = now;
            subscription.ModifiedBy = username;

            await _dbContext.SaveChangesAsync();

            return MapToViewModel(subscription);
        }

        public async Task DeleteAsync(int id, string username)
        {
            var subscription = await _dbContext.EmailSubscriptions.FirstOrDefaultAsync(s =>
                s.Id == id &&
                s.SubscriberUsername == username &&
                s.ModuleCode == ModuleCode &&
                !s.IsDeleted);

            if (subscription == null)
            {
                throw new InvalidOperationException("Subscription not found");
            }

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            subscription.IsDeleted = true;
            subscription.ModifiedUtc = now;
            subscription.ModifiedBy = username;

            await _dbContext.SaveChangesAsync();
        }

        public async Task<EmailSubscriptionViewModel> ToggleActiveAsync(int id, string username)
        {
            var subscription = await _dbContext.EmailSubscriptions.FirstOrDefaultAsync(s =>
                s.Id == id &&
                s.SubscriberUsername == username &&
                s.ModuleCode == ModuleCode &&
                !s.IsDeleted);

            if (subscription == null)
            {
                throw new InvalidOperationException("Subscription not found");
            }

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            subscription.ModifiedUtc = now;
            subscription.ModifiedBy = username;

            if (subscription.IsActive)
            {
                subscription.IsActive = false;
            }
            else
            {
                var nextExecutionUtc = ScheduleCalculator.CalculateNextExecutionUtc(
                    subscription.ScheduleConfigJson,
                    subscription.TimeZoneId,
                    now);

                if (!nextExecutionUtc.HasValue)
                {
                    throw new InvalidOperationException("Unable to calculate next execution time for the stored schedule and timezone");
                }

                subscription.IsActive = true;
                subscription.NextExecutionUtc = nextExecutionUtc.Value;
            }

            await _dbContext.SaveChangesAsync();

            return MapToViewModel(subscription);
        }

        private static string GetSubscriptionChargeType(EmailSubscription subscription)
        {
            if (TryGetChargeType(subscription.FilterConfigJson, out var chargeType))
            {
                return chargeType;
            }

            return ProjectsChargeType;
        }

        private static string GetRequestedChargeType(JsonElement filterConfig)
        {
            try
            {
                var parsedFilterConfig = filterConfig.Deserialize<NewProjectsFilterConfig>(CaseInsensitiveJsonOptions);

                var chargeType = parsedFilterConfig?.ChargeType?.Trim();
                return string.Equals(chargeType, ProposalsChargeType, StringComparison.OrdinalIgnoreCase)
                    ? ProposalsChargeType
                    : ProjectsChargeType;
            }
            catch
            {
                return ProjectsChargeType;
            }
        }

        private static bool TryGetChargeType(string filterConfigJson, out string chargeType)
        {
            chargeType = ProjectsChargeType;

            if (string.IsNullOrWhiteSpace(filterConfigJson))
            {
                return false;
            }

            try
            {
                var node = JsonNode.Parse(filterConfigJson) as JsonObject;
                var configuredChargeType = node?["chargeType"]?.GetValue<string>() ??
                    node?["ChargeType"]?.GetValue<string>();

                if (string.IsNullOrWhiteSpace(configuredChargeType))
                {
                    return false;
                }

                chargeType = string.Equals(configuredChargeType, ProposalsChargeType, StringComparison.OrdinalIgnoreCase)
                    ? ProposalsChargeType
                    : ProjectsChargeType;
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string GetSubjectForChargeType(string chargeType)
        {
            return string.Equals(chargeType, ProposalsChargeType, StringComparison.OrdinalIgnoreCase)
                ? ProposalsSubject
                : ProjectsSubject;
        }

        private static string BuildFilterConfigWithChargeType(JsonElement filterConfig, string chargeType)
        {
            var filterJson = filterConfig.GetRawText();
            var node = JsonNode.Parse(filterJson) as JsonObject ?? new JsonObject();
            node.Remove("chargeType");
            node.Remove("ChargeType");
            node["chargeType"] = chargeType;
            return node.ToJsonString();
        }

        private static EmailSubscriptionViewModel MapToViewModel(EmailSubscription subscription)
        {
            var schedule = JsonSerializer.Deserialize<ScheduleConfig>(subscription.ScheduleConfigJson, CaseInsensitiveJsonOptions) ?? new ScheduleConfig
            {
                Type = "daily",
                Hour = 8,
                Minute = 0
            };

            return new EmailSubscriptionViewModel
            {
                Id = subscription.Id,
                ModuleCode = subscription.ModuleCode,
                Subject = subscription.Subject,
                FilterConfig = ParseFilterConfig(subscription.FilterConfigJson),
                FilterConfigJson = subscription.FilterConfigJson,
                SubscriberDisplayName = subscription.SubscriberDisplayName,
                IsActive = subscription.IsActive,
                RollingWindowDays = subscription.RollingWindowDays,
                TimeZoneId = subscription.TimeZoneId,
                Schedule = schedule,
                LastExecutionUtc = subscription.LastExecutionUtc,
                NextExecutionUtc = subscription.NextExecutionUtc,
                LastErrorMessage = subscription.LastErrorMessage,
                ConsecutiveFailures = subscription.ConsecutiveFailures,
                CreatedUtc = subscription.CreatedUtc,
                ModifiedUtc = subscription.ModifiedUtc
            };
        }

        private static JsonElement ParseFilterConfig(string filterConfigJson)
        {
            if (string.IsNullOrWhiteSpace(filterConfigJson))
            {
                using var emptyDoc = JsonDocument.Parse("{}");
                return emptyDoc.RootElement.Clone();
            }

            try
            {
                using var filterDoc = JsonDocument.Parse(filterConfigJson);
                return filterDoc.RootElement.Clone();
            }
            catch (JsonException)
            {
                using var emptyDoc = JsonDocument.Parse("{}");
                return emptyDoc.RootElement.Clone();
            }
        }

        private static void ValidateRequest(JsonElement filterConfig, string timeZoneId, int rollingWindowDays)
        {
            if (rollingWindowDays < 1 || rollingWindowDays > 31)
            {
                throw new InvalidOperationException("Rolling window days must be between 1 and 31");
            }

            if (string.IsNullOrWhiteSpace(timeZoneId) || !IsValidTimeZoneId(timeZoneId))
            {
                throw new InvalidOperationException("Invalid timezone identifier");
            }

            if (filterConfig.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidOperationException("Filter configuration must be a JSON object");
            }

            NewProjectsFilterConfig? parsedFilterConfig;
            try
            {
                parsedFilterConfig = filterConfig.Deserialize<NewProjectsFilterConfig>(CaseInsensitiveJsonOptions);
            }
            catch (JsonException)
            {
                throw new InvalidOperationException("Filter configuration is invalid JSON");
            }

            if (parsedFilterConfig == null)
            {
                throw new InvalidOperationException("Filter configuration is required");
            }

            var chargeType = parsedFilterConfig.ChargeType?.Trim();
            if (!string.IsNullOrWhiteSpace(chargeType) && chargeType is not ("R" or "P"))
            {
                throw new InvalidOperationException("Filter configuration contains an invalid charge type");
            }
        }

        private static bool IsValidTimeZoneId(string timeZoneId)
        {
            var scheduleProbe = JsonSerializer.Serialize(new ScheduleConfig
            {
                Type = "daily",
                Hour = 8,
                Minute = 0
            });
            var nextExecution = ScheduleCalculator.CalculateNextExecutionUtc(scheduleProbe, timeZoneId.Trim());
            return nextExecution.HasValue;
        }

        private async Task<UserDetails?> ResolveUserDetailsAsync(string username)
        {
            foreach (var candidate in ExpandUsernameCandidates(username))
            {
                var details = await _userService.GetUserDetailsAsync(candidate);
                if (details != null)
                {
                    return details;
                }
            }

            return null;
        }

        private static IEnumerable<string> ExpandUsernameCandidates(string username)
        {
            var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (string.IsNullOrWhiteSpace(username))
            {
                return unique;
            }

            var trimmed = username.Trim();
            unique.Add(trimmed);

            var slashIndex = trimmed.LastIndexOf('\\');
            if (slashIndex >= 0 && slashIndex < trimmed.Length - 1)
            {
                unique.Add(trimmed[(slashIndex + 1)..]);
            }

            var atIndex = trimmed.IndexOf('@');
            if (atIndex > 0)
            {
                unique.Add(trimmed[..atIndex]);
            }

            return unique;
        }
    }
}
