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
        private const string DigestStatusQueued = "Queued";
        private const string DigestStatusProcessing = "Processing";
        private const string DigestStatusSent = "Sent";
        private const long WeekMilliseconds = 7L * 24 * 60 * 60 * 1000;

        [TestMethod]
        public async Task ShouldProcessPeriodAsync_ReturnsTrue_WhenTargetPeriodHasNoRow()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            var previousPeriodEndUtc = targetPeriodEndUtc - WeekMilliseconds;
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(previousPeriodEndUtc, DigestStatusFailed));
            await dataContext.SaveChangesAsync();

            var shouldProcess = await InvokeShouldProcessPeriodAsync(
                dataContext,
                targetPeriodEndUtc);

            Assert.IsTrue(shouldProcess);
        }

        [TestMethod]
        public async Task ShouldProcessPeriodAsync_ReturnsFalse_WhenTargetPeriodIsSent()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusSent));
            await dataContext.SaveChangesAsync();

            var shouldProcess = await InvokeShouldProcessPeriodAsync(
                dataContext,
                targetPeriodEndUtc);

            Assert.IsFalse(shouldProcess);
        }

        [TestMethod]
        public async Task ShouldProcessPeriodAsync_ReturnsTrue_WhenTargetPeriodIsFailedWithoutNotification()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusFailed));
            await dataContext.SaveChangesAsync();

            var shouldProcess = await InvokeShouldProcessPeriodAsync(
                dataContext,
                targetPeriodEndUtc);

            Assert.IsTrue(shouldProcess);
        }

        [TestMethod]
        public async Task ShouldProcessPeriodAsync_ReturnsFalse_WhenTargetPeriodIsFailedWithNotification()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusFailed, notificationId: 42));
            await dataContext.SaveChangesAsync();

            var shouldProcess = await InvokeShouldProcessPeriodAsync(
                dataContext,
                targetPeriodEndUtc);

            Assert.IsFalse(shouldProcess);
        }

        [TestMethod]
        public async Task ShouldProcessPeriodAsync_ReturnsFalse_WhenTargetPeriodIsProcessing()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusProcessing));
            await dataContext.SaveChangesAsync();

            var shouldProcess = await InvokeShouldProcessPeriodAsync(
                dataContext,
                targetPeriodEndUtc);

            Assert.IsFalse(shouldProcess);
        }

        [TestMethod]
        public async Task ShouldProcessPeriodAsync_ReturnsFalse_WhenTargetPeriodIsQueued()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusQueued));
            await dataContext.SaveChangesAsync();

            var shouldProcess = await InvokeShouldProcessPeriodAsync(
                dataContext,
                targetPeriodEndUtc);

            Assert.IsFalse(shouldProcess);
        }

        [TestMethod]
        public async Task TryClaimDigestReportAsync_ReturnsFalse_WhenTargetPeriodAlreadyExists()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            var periodStartUtc = targetPeriodEndUtc - WeekMilliseconds;
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusSent));
            await dataContext.SaveChangesAsync();

            var claimed = await InvokeTryClaimDigestReportAsync(
                dataContext,
                periodStartUtc,
                targetPeriodEndUtc);

            Assert.IsFalse(claimed);
        }

        [TestMethod]
        public async Task TryClaimDigestReportAsync_ReturnsTrue_ThenFalse_ForSamePeriod()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            var periodStartUtc = targetPeriodEndUtc - WeekMilliseconds;

            var firstClaim = await InvokeTryClaimDigestReportAsync(
                dataContext,
                periodStartUtc,
                targetPeriodEndUtc);
            var secondClaim = await InvokeTryClaimDigestReportAsync(
                dataContext,
                periodStartUtc,
                targetPeriodEndUtc);

            Assert.IsTrue(firstClaim);
            Assert.IsFalse(secondClaim);
        }

        [TestMethod]
        public async Task TryClaimDigestReportAsync_ReturnsTrue_WhenRetryingFailedPeriodWithoutNotification()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            var periodStartUtc = targetPeriodEndUtc - WeekMilliseconds;
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusFailed));
            await dataContext.SaveChangesAsync();

            var claimed = await InvokeTryClaimDigestReportAsync(
                dataContext,
                periodStartUtc,
                targetPeriodEndUtc);

            var report = await dataContext.WeeklyErrorsReports.SingleAsync(x => x.PeriodEndUtc == targetPeriodEndUtc);
            Assert.IsTrue(claimed);
            Assert.AreEqual(DigestStatusProcessing, report.Status);
            Assert.IsNull(report.ErrorMessage);
            Assert.AreEqual(2, report.AttemptCount);
        }

        [TestMethod]
        public async Task TryClaimDigestReportAsync_ReturnsFalse_WhenFailedPeriodHasNotification()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            var periodStartUtc = targetPeriodEndUtc - WeekMilliseconds;
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusFailed, notificationId: 42));
            await dataContext.SaveChangesAsync();

            var claimed = await InvokeTryClaimDigestReportAsync(
                dataContext,
                periodStartUtc,
                targetPeriodEndUtc);

            Assert.IsFalse(claimed);
        }

        [TestMethod]
        public void GetTargetPeriodEndUtc_ReturnsCurrentBoundary_WhenAfterBoundary()
        {
            var nowUtc = new DateTimeOffset(2026, 4, 6, 12, 30, 0, TimeSpan.Zero);

            var boundaryUtc = DateTimeOffset.FromUnixTimeMilliseconds(InvokeGetTargetPeriodEndUtc(nowUtc));

            Assert.AreEqual(new DateTimeOffset(2026, 4, 6, 12, 0, 0, TimeSpan.Zero), boundaryUtc);
        }

        [TestMethod]
        public void GetTargetPeriodEndUtc_ReturnsPreviousBoundary_WhenBeforeBoundary()
        {
            var nowUtc = new DateTimeOffset(2026, 4, 6, 11, 59, 59, TimeSpan.Zero);

            var boundaryUtc = DateTimeOffset.FromUnixTimeMilliseconds(InvokeGetTargetPeriodEndUtc(nowUtc));

            Assert.AreEqual(new DateTimeOffset(2026, 3, 30, 12, 0, 0, TimeSpan.Zero), boundaryUtc);
        }

        [TestMethod]
        public void GetTargetPeriodEndUtc_ReturnsCurrentBoundary_AfterFormerScheduleWindow()
        {
            var nowUtc = new DateTimeOffset(2026, 4, 6, 14, 0, 0, TimeSpan.Zero);

            var boundaryUtc = DateTimeOffset.FromUnixTimeMilliseconds(InvokeGetTargetPeriodEndUtc(nowUtc));

            Assert.AreEqual(new DateTimeOffset(2026, 4, 6, 12, 0, 0, TimeSpan.Zero), boundaryUtc);
        }

        [TestMethod]
        public async Task MarkDigestReportQueuedAsync_TransitionsProcessingRow()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusProcessing));
            await dataContext.SaveChangesAsync();

            await InvokeMarkDigestReportQueuedAsync(
                dataContext,
                targetPeriodEndUtc,
                notificationId: 42,
                "Weekly Subject",
                isTest: false,
                totalOccurrences: 5);

            var report = await dataContext.WeeklyErrorsReports.SingleAsync(x => x.PeriodEndUtc == targetPeriodEndUtc);
            Assert.AreEqual(DigestStatusQueued, report.Status);
            Assert.AreEqual(42, report.NotificationId);
            Assert.AreEqual("Weekly Subject", report.Subject);
            Assert.AreEqual(5, report.TotalOccurrences);
        }

        [TestMethod]
        public async Task MarkDigestReportQueuedAsync_ThrowsWhenRowIsNotProcessing()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusSent));
            await dataContext.SaveChangesAsync();

            var threw = false;
            try
            {
                await InvokeMarkDigestReportQueuedAsync(
                    dataContext,
                    targetPeriodEndUtc,
                    notificationId: 42,
                    "Weekly Subject",
                    isTest: false,
                    totalOccurrences: 5);
            }
            catch (InvalidOperationException)
            {
                threw = true;
            }

            Assert.IsTrue(threw);
        }

        [TestMethod]
        public async Task MarkDigestReportFailedAsync_TransitionsProcessingRow()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusProcessing));
            await dataContext.SaveChangesAsync();

            await InvokeMarkDigestReportFailedAsync(
                dataContext,
                targetPeriodEndUtc,
                "Send failed",
                isTest: false,
                totalOccurrences: 0);

            var report = await dataContext.WeeklyErrorsReports.SingleAsync(x => x.PeriodEndUtc == targetPeriodEndUtc);
            Assert.AreEqual(DigestStatusFailed, report.Status);
            Assert.AreEqual("Send failed", report.ErrorMessage);
            Assert.AreEqual(0, report.TotalOccurrences);
        }

        [TestMethod]
        public async Task ReconcileDigestReportDispatchStatusAsync_TransitionsQueuedToSent()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusQueued, notificationId: 12));
            dataContext.Notifications.Add(
                CreateNotification(
                    id: 12,
                    status: DigestStatusSent,
                    sentTimeUtc: targetPeriodEndUtc + 5000));
            await dataContext.SaveChangesAsync();

            await InvokeReconcileDigestReportDispatchStatusAsync(dataContext);

            var report = await dataContext.WeeklyErrorsReports.SingleAsync(x => x.PeriodEndUtc == targetPeriodEndUtc);
            Assert.AreEqual(DigestStatusSent, report.Status);
            Assert.AreEqual(targetPeriodEndUtc + 5000, report.SentUtc);
            Assert.IsNull(report.ErrorMessage);
        }

        [TestMethod]
        public async Task ReconcileDigestReportDispatchStatusAsync_TransitionsQueuedToFailed_WhenNotificationAbandoned()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusQueued, notificationId: 13));
            dataContext.Notifications.Add(
                CreateNotification(
                    id: 13,
                    status: "Abandoned",
                    errorMessage: "Retry limit exceeded"));
            await dataContext.SaveChangesAsync();

            await InvokeReconcileDigestReportDispatchStatusAsync(dataContext);

            var report = await dataContext.WeeklyErrorsReports.SingleAsync(x => x.PeriodEndUtc == targetPeriodEndUtc);
            Assert.AreEqual(DigestStatusFailed, report.Status);
            Assert.IsNull(report.NotificationId);
            Assert.AreEqual("Retry limit exceeded", report.ErrorMessage);
        }

        [TestMethod]
        public async Task ShouldProcessPeriodAsync_ReturnsTrue_AfterQueuedNotificationIsAbandoned()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusQueued, notificationId: 13));
            dataContext.Notifications.Add(
                CreateNotification(
                    id: 13,
                    status: "Abandoned",
                    errorMessage: "Retry limit exceeded"));
            await dataContext.SaveChangesAsync();

            await InvokeReconcileDigestReportDispatchStatusAsync(dataContext);

            var shouldProcess = await InvokeShouldProcessPeriodAsync(
                dataContext,
                targetPeriodEndUtc);

            Assert.IsTrue(shouldProcess);
        }

        [TestMethod]
        public async Task TryClaimDigestReportAsync_ReturnsTrue_AfterQueuedNotificationIsAbandoned()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            var periodStartUtc = targetPeriodEndUtc - WeekMilliseconds;
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusQueued, notificationId: 13));
            dataContext.Notifications.Add(
                CreateNotification(
                    id: 13,
                    status: "Abandoned",
                    errorMessage: "Retry limit exceeded"));
            await dataContext.SaveChangesAsync();

            await InvokeReconcileDigestReportDispatchStatusAsync(dataContext);

            var claimed = await InvokeTryClaimDigestReportAsync(
                dataContext,
                periodStartUtc,
                targetPeriodEndUtc);

            var report = await dataContext.WeeklyErrorsReports.SingleAsync(x => x.PeriodEndUtc == targetPeriodEndUtc);
            Assert.IsTrue(claimed);
            Assert.AreEqual(DigestStatusProcessing, report.Status);
            Assert.IsNull(report.NotificationId);
            Assert.AreEqual(2, report.AttemptCount);
        }

        [TestMethod]
        public async Task ReconcileDigestReportDispatchStatusAsync_TransitionsProcessingToQueued_WhenNotificationFailed()
        {
            await using var dataContext = CreateDataContext();
            var targetPeriodEndUtc = 1730000000000L;
            dataContext.WeeklyErrorsReports.Add(
                CreateReport(targetPeriodEndUtc, DigestStatusProcessing, notificationId: 14));
            dataContext.Notifications.Add(
                CreateNotification(
                    id: 14,
                    status: DigestStatusFailed,
                    retryCount: 1));
            await dataContext.SaveChangesAsync();

            await InvokeReconcileDigestReportDispatchStatusAsync(dataContext);

            var report = await dataContext.WeeklyErrorsReports.SingleAsync(x => x.PeriodEndUtc == targetPeriodEndUtc);
            Assert.AreEqual(DigestStatusQueued, report.Status);
            Assert.AreEqual(2, report.AttemptCount);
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
            int? notificationId = null)
        {
            var periodStartUtc = periodEndUtc - WeekMilliseconds;
            var nowTimestampUtc = periodEndUtc + 1;
            return new WeeklyErrorsReport
            {
                AttemptCount = 1,
                CreatedUtc = nowTimestampUtc,
                ErrorMessage = null,
                IsTest = false,
                LastAttemptUtc = nowTimestampUtc,
                ModifiedUtc = nowTimestampUtc,
                NotificationId = notificationId,
                PeriodEndUtc = periodEndUtc,
                PeriodStartUtc = periodStartUtc,
                SentUtc = null,
                Status = status,
                Subject = null,
                TotalOccurrences = 0
            };
        }

        private static Notification CreateNotification(
            int id,
            string status,
            int retryCount = 0,
            long? sentTimeUtc = null,
            string? errorMessage = null)
        {
            var nowTimestampUtc = 1730000000100L;
            return new Notification
            {
                Id = id,
                Type = "Email",
                SenderIdentifier = "sender@atwell.com",
                Recipient = "[\"portal@atwell.com\"]",
                Subject = "Weekly Subject",
                Body = "Weekly Body",
                IsHtml = false,
                Priority = 1,
                ScheduledSendTimeUtc = nowTimestampUtc,
                SentTimeUtc = sentTimeUtc,
                Status = status,
                RetryCount = retryCount,
                ErrorMessage = errorMessage,
                CreatedUtc = nowTimestampUtc,
                CreatedBy = "test",
                ModifiedUtc = nowTimestampUtc,
                ModifiedBy = "test",
                IsDeleted = false
            };
        }

        private static async Task<bool> InvokeShouldProcessPeriodAsync(
            UnifiedPlatformDataContext dataContext,
            long targetPeriodEndUtc)
        {
            var method = typeof(BreakingErrorWeeklyDigestService).GetMethod(
                "ShouldProcessPeriodAsync",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(method);
            var invocation = method.Invoke(
                null,
                [dataContext, targetPeriodEndUtc, CancellationToken.None]);
            Assert.IsNotNull(invocation);
            return await (Task<bool>)invocation;
        }

        private static async Task<bool> InvokeTryClaimDigestReportAsync(
            UnifiedPlatformDataContext dataContext,
            long periodStartTimestampUtc,
            long periodEndTimestampUtc)
        {
            var method = typeof(BreakingErrorWeeklyDigestService).GetMethod(
                "TryClaimDigestReportAsync",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(method);
            var invocation = method.Invoke(
                null,
                [dataContext, periodStartTimestampUtc, periodEndTimestampUtc, CancellationToken.None]);
            Assert.IsNotNull(invocation);
            return await (Task<bool>)invocation;
        }

        private static long InvokeGetTargetPeriodEndUtc(DateTimeOffset nowUtc)
        {
            var method = typeof(BreakingErrorWeeklyDigestService).GetMethod(
                "GetTargetPeriodEndUtc",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(method);
            var invocation = method.Invoke(
                null,
                [nowUtc]);
            Assert.IsNotNull(invocation);
            return (long)invocation;
        }

        private static async Task InvokeMarkDigestReportQueuedAsync(
            UnifiedPlatformDataContext dataContext,
            long periodEndTimestampUtc,
            int notificationId,
            string subject,
            bool isTest,
            int totalOccurrences)
        {
            var method = typeof(BreakingErrorWeeklyDigestService).GetMethod(
                "MarkDigestReportQueuedAsync",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(method);
            var invocation = method.Invoke(
                null,
                [dataContext, periodEndTimestampUtc, notificationId, subject, isTest, totalOccurrences, CancellationToken.None]);
            Assert.IsNotNull(invocation);
            await (Task)invocation;
        }

        private static async Task InvokeMarkDigestReportFailedAsync(
            UnifiedPlatformDataContext dataContext,
            long periodEndTimestampUtc,
            string errorMessage,
            bool isTest,
            int totalOccurrences)
        {
            var method = typeof(BreakingErrorWeeklyDigestService).GetMethod(
                "MarkDigestReportFailedAsync",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(method);
            var invocation = method.Invoke(
                null,
                [dataContext, periodEndTimestampUtc, errorMessage, isTest, totalOccurrences, CancellationToken.None]);
            Assert.IsNotNull(invocation);
            await (Task)invocation;
        }

        private static async Task InvokeReconcileDigestReportDispatchStatusAsync(
            UnifiedPlatformDataContext dataContext)
        {
            var method = typeof(BreakingErrorWeeklyDigestService).GetMethod(
                "ReconcileDigestReportDispatchStatusAsync",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(method);
            var invocation = method.Invoke(
                null,
                [dataContext, CancellationToken.None]);
            Assert.IsNotNull(invocation);
            await (Task)invocation;
        }
    }
}
