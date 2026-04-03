using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.Models.SupportSchema;
using UnifiedPlatform.WebApi.Modules.Support.Services;

namespace UnifiedPlatform.Test.WebApi
{
    [TestClass]
    public class TrendingServiceTests
    {
        [TestMethod]
        public async Task GetMostRecentBreakingLogsAsync_WhenDataJsonContainsTelemetry_ProjectsFields()
        {
            await using var context = CreateDbContext(nameof(GetMostRecentBreakingLogsAsync_WhenDataJsonContainsTelemetry_ProjectsFields));
            context.ClientLogs.Add(new ClientLog
            {
                LogLevel = "error",
                LogMessage = "HTTP 500",
                Data = "{\"category\":\"http\",\"errorCode\":\"HTTP_500\",\"feature\":\"support\",\"normalizedRoute\":\"/support/admin\",\"operationName\":\"Support.Diagnostics.Load\",\"traceId\":\"trace-1\",\"requestId\":\"request-1\",\"requestIdSource\":\"request-id\",\"source\":\"credentials-interceptor\",\"userId\":\"u123\",\"displayName\":\"Jane Doe\"}",
                Source = "fallback-source",
                UserName = "fallback-user",
                TimestampUtc = 1730000001000
            });
            context.ClientLogs.Add(new ClientLog
            {
                LogLevel = "warn",
                LogMessage = "non-breaking",
                TimestampUtc = 1730000002000
            });
            await context.SaveChangesAsync();

            var service = CreateService(context);
            var result = await service.GetMostRecentBreakingLogsAsync();

            Assert.IsTrue(result.IsSuccess);
            var logs = result.Value.ToList();
            Assert.AreEqual(1, logs.Count);
            var log = logs[0];
            Assert.AreEqual("support", log.Feature);
            Assert.AreEqual("/support/admin", log.NormalizedRoute);
            Assert.AreEqual("Support.Diagnostics.Load", log.OperationName);
            Assert.AreEqual("trace-1", log.TraceId);
            Assert.AreEqual("request-1", log.RequestId);
            Assert.AreEqual("request-id", log.RequestIdSource);
            Assert.AreEqual("credentials-interceptor", log.Source);
            Assert.AreEqual("u123", log.UserId);
            Assert.AreEqual("Jane Doe", log.UserName);
        }

        [TestMethod]
        public async Task GetMostRecentBreakingLogsAsync_WhenDataJsonInvalid_FallsBackToPersistedFields()
        {
            await using var context = CreateDbContext(nameof(GetMostRecentBreakingLogsAsync_WhenDataJsonInvalid_FallsBackToPersistedFields));
            context.ClientLogs.Add(new ClientLog
            {
                LogLevel = "error",
                LogMessage = "Runtime failure",
                Data = "not-json",
                Source = "global-error-handler",
                UserName = "AHI\\test.user",
                TimestampUtc = 1730000003000
            });
            await context.SaveChangesAsync();

            var service = CreateService(context);
            var result = await service.GetMostRecentBreakingLogsAsync();

            Assert.IsTrue(result.IsSuccess);
            var log = result.Value.Single();
            Assert.AreEqual("global-error-handler", log.Source);
            Assert.AreEqual("AHI\\test.user", log.UserName);
            Assert.IsNull(log.Feature);
            Assert.IsNull(log.TraceId);
            Assert.IsNull(log.RequestId);
        }

        [TestMethod]
        public async Task GetTrendingAsync_WhenSnapshotUsesCompositeErrorCode_UsesBaseErrorCodeMappingFallback()
        {
            await using var context = CreateDbContext(nameof(GetTrendingAsync_WhenSnapshotUsesCompositeErrorCode_UsesBaseErrorCodeMappingFallback));

            var article = new SupportArticle
            {
                Id = 1001,
                Slug = "http-500-support-load",
                Title = "Handle HTTP 500 in Support Diagnostics",
                Summary = "Troubleshooting guidance for support diagnostics failures.",
                ContentJson = "{}",
                Status = 0,
                CreatedAt = 1730000000000,
                CreatedBy = "AHI\\test.user"
            };
            context.SupportArticles.Add(article);
            context.ErrorCodeMappings.Add(new ErrorCodeMapping
            {
                Id = 2001,
                ErrorCode = "500",
                ArticleId = article.Id,
                Description = "HTTP 500 failures",
                IsActive = true,
                CreatedAt = 1730000000000,
                CreatedBy = "AHI\\test.user"
            });
            context.TrendingIssueSnapshots.Add(new TrendingIssueSnapshot
            {
                Id = 3001,
                CapturedAt = 1730000010000,
                ErrorCode = "500|Support.Diagnostics.Load",
                DisplayText = "HTTP 500",
                Title = "HTTP 500",
                Count = 7,
                HasArticle = false
            });
            await context.SaveChangesAsync();

            var service = CreateService(context);
            var result = await service.GetTrendingAsync();

            Assert.IsTrue(result.IsSuccess);
            var issues = result.Value.ToList();
            Assert.AreEqual(1, issues.Count);
            var issue = issues[0];
            Assert.AreEqual("500|Support.Diagnostics.Load", issue.ErrorCode);
            Assert.IsTrue(issue.HasArticle);
            Assert.AreEqual(article.Id, issue.ArticleId);
            Assert.AreEqual(article.Title, issue.ArticleTitle);
            Assert.AreEqual(article.Slug, issue.ArticleSlug);
            Assert.AreEqual("HTTP 500 failures", issue.DisplayText);
            Assert.AreEqual(1, issue.LinkedArticles.Count);
        }

        [TestMethod]
        public async Task GetMostRecentDiagnosticsAsync_WhenApplicationInsightsQueriesFail_ReturnsBreakingLogsBestEffort()
        {
            await using var context = CreateDbContext(nameof(GetMostRecentDiagnosticsAsync_WhenApplicationInsightsQueriesFail_ReturnsBreakingLogsBestEffort));
            context.ClientLogs.Add(new ClientLog
            {
                LogLevel = "error",
                LogMessage = "Breaking runtime failure",
                Data = "{\"category\":\"runtime\",\"operationName\":\"Support.Diagnostics.Load\",\"traceId\":\"trace-xyz\"}",
                Source = "global-error-handler",
                UserName = "AHI\\test.user",
                TimestampUtc = 1730000004000
            });
            await context.SaveChangesAsync();

            var service = CreateService(context);
            var result = await service.GetMostRecentDiagnosticsAsync();

            Assert.IsTrue(result.IsSuccess);
            Assert.IsNotNull(result.Value);
            Assert.AreEqual(0, result.Value.ApplicationInsightsErrors.Count);
            Assert.AreEqual(0, result.Value.PageUsageEvents.Count);
            Assert.AreEqual(1, result.Value.BreakingClientLogs.Count);
            Assert.AreEqual("Support.Diagnostics.Load", result.Value.BreakingClientLogs[0].OperationName);
            Assert.AreEqual("trace-xyz", result.Value.BreakingClientLogs[0].TraceId);
        }

        private static UnifiedPlatformDataContext CreateDbContext(string databaseName)
        {
            var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
                .UseInMemoryDatabase(databaseName)
                .Options;

            return new UnifiedPlatformDataContext(options);
        }

        private static TrendingService CreateService(UnifiedPlatformDataContext context)
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
            var logger = new Mock<ILogger<TrendingService>>();
            return new TrendingService(context, configuration, logger.Object);
        }
    }
}
