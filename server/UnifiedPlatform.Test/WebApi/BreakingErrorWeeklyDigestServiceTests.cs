using System.Reflection;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.WebApi.Modules.Logging.Services;

namespace UnifiedPlatform.Test.WebApi
{
    [TestClass]
    public class BreakingErrorWeeklyDigestServiceTests
    {
        private const string DigestStatusFailed = "Failed";
        private const string DigestStatusProcessing = "Processing";
        private const string DigestStatusSent = "Sent";
        private const long WeekMilliseconds = 7L * 24 * 60 * 60 * 1000;
        private const long LockWindowMilliseconds = 15L * 60 * 1000;

        [TestMethod]
        public async Task ShouldProcessPeriodAsync_IgnoresFailedRowsFromOlderPeriods()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            var previousPeriodEndUtc = targetPeriodEndUtc - WeekMilliseconds;
            var nowTimestampUtc = targetPeriodEndUtc + 60000;

            dataContext.WeeklyErrorsReports.Add(
                CreateReport(previousPeriodEndUtc, DigestStatusFailed, nowTimestampUtc - 30000));
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusSent, nowTimestampUtc - 30000));
            await dataContext.SaveChangesAsync();

            var shouldProcess = await InvokeShouldProcessPeriodAsync(
                dataContext,
                targetPeriodEndUtc,
                nowTimestampUtc);

            Assert.IsFalse(shouldProcess);
        }

        [TestMethod]
        public async Task HasRetryableDigestReportForPeriodAsync_IgnoresOlderRetryableRows()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            var previousPeriodEndUtc = targetPeriodEndUtc - WeekMilliseconds;
            var nowTimestampUtc = targetPeriodEndUtc + 60000;

            dataContext.WeeklyErrorsReports.Add(
                CreateReport(previousPeriodEndUtc, DigestStatusFailed, nowTimestampUtc - 30000));
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusSent, nowTimestampUtc - 30000));
            await dataContext.SaveChangesAsync();

            var hasRetryableForTarget = await InvokeHasRetryableDigestReportForPeriodAsync(
                dataContext,
                targetPeriodEndUtc,
                nowTimestampUtc);

            Assert.IsFalse(hasRetryableForTarget);
        }

        [TestMethod]
        public async Task HasRetryableDigestReportForPeriodAsync_ReturnsTrueForStaleProcessingInTargetPeriod()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            var nowTimestampUtc = targetPeriodEndUtc + 60000;
            var staleAttemptTimestampUtc = nowTimestampUtc - LockWindowMilliseconds - 1;

            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusProcessing, staleAttemptTimestampUtc));
            await dataContext.SaveChangesAsync();

            var hasRetryableForTarget = await InvokeHasRetryableDigestReportForPeriodAsync(
                dataContext,
                targetPeriodEndUtc,
                nowTimestampUtc);

            Assert.IsTrue(hasRetryableForTarget);
        }

        private static UnifiedPlatformDataContext CreateDataContext()
        {
            var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
                .UseInMemoryDatabase($"digest-policy-{Guid.NewGuid():N}")
                .Options;
            return new UnifiedPlatformDataContext(options);
        }

        private static WeeklyErrorsReport CreateReport(
            long periodEndUtc,
            string status,
            long? lastAttemptUtc)
        {
            var periodStartUtc = periodEndUtc - WeekMilliseconds;
            var nowTimestampUtc = periodEndUtc + 1;
            return new WeeklyErrorsReport
            {
                AttemptCount = 1,
                CreatedUtc = nowTimestampUtc,
                ErrorMessage = null,
                IsTest = false,
                LastAttemptUtc = lastAttemptUtc,
                ModifiedUtc = nowTimestampUtc,
                PeriodEndUtc = periodEndUtc,
                PeriodStartUtc = periodStartUtc,
                SentUtc = null,
                Status = status,
                Subject = null,
                TotalOccurrences = 0
            };
        }

        private static async Task<bool> InvokeShouldProcessPeriodAsync(
            UnifiedPlatformDataContext dataContext,
            long targetPeriodEndUtc,
            long nowTimestampUtc)
        {
            var method = typeof(BreakingErrorWeeklyDigestService).GetMethod(
                "ShouldProcessPeriodAsync",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(method);
            var invocation = method.Invoke(
                null,
                [dataContext, targetPeriodEndUtc, nowTimestampUtc, CancellationToken.None]);
            Assert.IsNotNull(invocation);
            return await (Task<bool>)invocation;
        }

        private static async Task<bool> InvokeHasRetryableDigestReportForPeriodAsync(
            UnifiedPlatformDataContext dataContext,
            long targetPeriodEndUtc,
            long nowTimestampUtc)
        {
            var method = typeof(BreakingErrorWeeklyDigestService).GetMethod(
                "HasRetryableDigestReportForPeriodAsync",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(method);
            var invocation = method.Invoke(
                null,
                [dataContext, targetPeriodEndUtc, nowTimestampUtc, CancellationToken.None]);
            Assert.IsNotNull(invocation);
            return await (Task<bool>)invocation;
        }
    }
}
