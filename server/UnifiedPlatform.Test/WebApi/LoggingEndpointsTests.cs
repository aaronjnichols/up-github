using System.Security.Claims;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.Logging;
using UnifiedPlatform.WebApi.Modules.Logging.ViewModels;

namespace UnifiedPlatform.Test.WebApi
{
    [TestClass]
    public class LoggingEndpointsTests
    {
        [TestMethod]
        public async Task CreateLogAsync_WhenRequestIsInvalid_ReturnsOkAndTracksValidationTelemetry()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            var request = new CreateBreakingClientLogRequest
            {
                Level = "error",
                Message = "Failed operation",
                Data = new BreakingClientLogDataRequest
                {
                    IsBreaking = false,
                    Category = "invalid",
                    SessionId = "session-1",
                    Source = "credentials-interceptor",
                    TraceId = "trace-1",
                    TimestampUtc = 0
                }
            };

            var result = await LoggingEndpoints.CreateLogAsync(
                request,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
            loggingService.Verify(x => x.Log(It.IsAny<ClientLogViewModel>()), Times.Never);
            emailService.Verify(
                x => x.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<List<string>>(),
                    It.IsAny<bool>(),
                    It.IsAny<List<FileAttachmentViewModel>?>()),
                Times.Never);
            applicationInsightsService.Verify(
                x => x.TrackTelemetryHealthAsync(
                    "ClientLogs.ValidationFailed",
                    It.IsAny<IReadOnlyDictionary<string, string>>()),
                Times.Once);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenUserIsUnauthenticated_UsesFallbackUsername()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            var request = CreateValidRequest();

            var result = await LoggingEndpoints.CreateLogAsync(
                request,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
            loggingService.Verify(
                x => x.Log(It.Is<ClientLogViewModel>(log => log.Username == "Unauthenticated User")),
                Times.Once);
            emailService.Verify(
                x => x.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<List<string>>(),
                    It.IsAny<bool>(),
                    It.IsAny<List<FileAttachmentViewModel>?>()),
                Times.Never);
            applicationInsightsService.Verify(
                x => x.TrackTelemetryHealthAsync(
                    It.IsAny<string>(),
                    It.IsAny<IReadOnlyDictionary<string, string>>()),
                Times.Never);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenAnonymousRequestsExceedConfiguredRateLimit_ReturnsTooManyRequests()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            configuration.Setup(x => x["TelemetryAlerts:AnonymousRateLimitWindowSeconds"]).Returns("60");
            configuration.Setup(x => x["TelemetryAlerts:AnonymousRateLimitMaxRequests"]).Returns("1");
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            var request = CreateValidRequest();

            var firstResult = await LoggingEndpoints.CreateLogAsync(
                request,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context);

            var secondResult = await LoggingEndpoints.CreateLogAsync(
                request,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context);

            var firstStatus = firstResult as IStatusCodeHttpResult;
            var secondStatus = secondResult as IStatusCodeHttpResult;
            Assert.IsNotNull(firstStatus);
            Assert.IsNotNull(secondStatus);
            Assert.AreEqual(StatusCodes.Status200OK, firstStatus.StatusCode);
            Assert.AreEqual(StatusCodes.Status429TooManyRequests, secondStatus.StatusCode);
            Assert.IsTrue(context.Response.Headers.TryGetValue("Retry-After", out _));
            loggingService.Verify(x => x.Log(It.IsAny<ClientLogViewModel>()), Times.Once);
            applicationInsightsService.Verify(
                x => x.TrackTelemetryHealthAsync(
                    "ClientLogs.AnonymousRateLimited",
                    It.IsAny<IReadOnlyDictionary<string, string>>()),
                Times.Once);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenAnonymousSourceChanges_AppliesSameRateLimitBucket()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            configuration.Setup(x => x["TelemetryAlerts:AnonymousRateLimitWindowSeconds"]).Returns("60");
            configuration.Setup(x => x["TelemetryAlerts:AnonymousRateLimitMaxRequests"]).Returns("1");
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            var firstRequest = CreateValidRequest();
            firstRequest.Data!.Source = "credentials-interceptor";
            var secondRequest = CreateValidRequest();
            secondRequest.Data!.Source = "different-client-source";

            var firstResult = await LoggingEndpoints.CreateLogAsync(
                firstRequest,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context);

            var secondResult = await LoggingEndpoints.CreateLogAsync(
                secondRequest,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context);

            var firstStatus = firstResult as IStatusCodeHttpResult;
            var secondStatus = secondResult as IStatusCodeHttpResult;
            Assert.IsNotNull(firstStatus);
            Assert.IsNotNull(secondStatus);
            Assert.AreEqual(StatusCodes.Status200OK, firstStatus.StatusCode);
            Assert.AreEqual(StatusCodes.Status429TooManyRequests, secondStatus.StatusCode);
            loggingService.Verify(x => x.Log(It.IsAny<ClientLogViewModel>()), Times.Once);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenUserIsAuthenticated_DoesNotApplyAnonymousRateLimit()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            configuration.Setup(x => x["TelemetryAlerts:AnonymousRateLimitWindowSeconds"]).Returns("60");
            configuration.Setup(x => x["TelemetryAlerts:AnonymousRateLimitMaxRequests"]).Returns("1");
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            context.User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    [new Claim(ClaimTypes.Name, "AHI\\test.user")],
                    "test"));
            var request = CreateValidRequest();

            var firstResult = await LoggingEndpoints.CreateLogAsync(
                request,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context);

            var secondResult = await LoggingEndpoints.CreateLogAsync(
                request,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context);

            var firstStatus = firstResult as IStatusCodeHttpResult;
            var secondStatus = secondResult as IStatusCodeHttpResult;
            Assert.IsNotNull(firstStatus);
            Assert.IsNotNull(secondStatus);
            Assert.AreEqual(StatusCodes.Status200OK, firstStatus.StatusCode);
            Assert.AreEqual(StatusCodes.Status200OK, secondStatus.StatusCode);
            loggingService.Verify(x => x.Log(It.IsAny<ClientLogViewModel>()), Times.Exactly(2));
            applicationInsightsService.Verify(
                x => x.TrackTelemetryHealthAsync(
                    "ClientLogs.AnonymousRateLimited",
                    It.IsAny<IReadOnlyDictionary<string, string>>()),
                Times.Never);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenTelemetryHarnessSourceIsUnauthenticatedInDevelopment_UsesTelemetryTestUsername()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            var hostEnvironment = new Mock<IWebHostEnvironment>();
            hostEnvironment.SetupGet(x => x.EnvironmentName).Returns(Environments.Development);
            var request = CreateValidRequest();
            request.Data!.Source = "telemetry-dev-harness";

            var result = await LoggingEndpoints.CreateLogAsync(
                request,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context,
                hostEnvironment.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
            loggingService.Verify(
                x => x.Log(It.Is<ClientLogViewModel>(log => log.Username == "Telemetry Test")),
                Times.Once);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenTelemetryHarnessSourceIsAuthenticatedInProduction_UsesAuthenticatedUsername()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            context.User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    [new Claim(ClaimTypes.Name, "AHI\\authenticated.user")],
                    "test"));
            var request = CreateValidRequest();
            request.Data!.Source = "telemetry-dev-harness";

            var result = await LoggingEndpoints.CreateLogAsync(
                request,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
            loggingService.Verify(
                x => x.Log(It.Is<ClientLogViewModel>(log => log.Username == "AHI\\authenticated.user")),
                Times.Once);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenRequestIsValid_MapsAndLogsPayload()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            var logger = new Mock<ILogger<Module>>();
            ClientLogViewModel? capturedLog = null;
            loggingService
                .Setup(x => x.Log(It.IsAny<ClientLogViewModel>()))
                .Callback<ClientLogViewModel>(log => capturedLog = log)
                .Returns(Task.CompletedTask);
            var context = new DefaultHttpContext();
            context.Request.Headers.Referer = "https://portal.atwell.com/support";
            context.User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    [new Claim(ClaimTypes.Name, "AHI\\test.user")],
                    "test"));

            var request = CreateValidRequest();

            var result = await LoggingEndpoints.CreateLogAsync(
                request,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
            loggingService.Verify(x => x.Log(It.IsAny<ClientLogViewModel>()), Times.Once);
            Assert.IsNotNull(capturedLog);
            Assert.AreEqual("error", capturedLog.Level);
            Assert.AreEqual("Breaking failure", capturedLog.Message);
            Assert.AreEqual("AHI\\test.user", capturedLog.Username);
            Assert.AreEqual("https://portal.atwell.com/support", capturedLog.Source);
            Assert.AreEqual(DateTimeOffset.FromUnixTimeMilliseconds(1730000000000).UtcDateTime, capturedLog.Timestamp);
            Assert.IsInstanceOfType(capturedLog.Data, typeof(BreakingClientLogDataRequest));

            var data = (BreakingClientLogDataRequest)capturedLog.Data!;
            Assert.AreEqual(true, data.IsBreaking);
            Assert.AreEqual("http", data.Category);
            Assert.AreEqual("trace-1", data.TraceId);
            Assert.AreEqual("session-1", data.SessionId);
            Assert.AreEqual("credentials-interceptor", data.Source);
            emailService.Verify(
                x => x.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<List<string>>(),
                    It.IsAny<bool>(),
                    It.IsAny<List<FileAttachmentViewModel>?>()),
                Times.Never);
            applicationInsightsService.Verify(
                x => x.TrackTelemetryHealthAsync(
                    It.IsAny<string>(),
                    It.IsAny<IReadOnlyDictionary<string, string>>()),
                Times.Never);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenPersistenceFails_ReturnsOkAndTracksTelemetryHealth()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            var logger = new Mock<ILogger<Module>>();
            loggingService
                .Setup(x => x.Log(It.IsAny<ClientLogViewModel>()))
                .ThrowsAsync(new InvalidOperationException("Database unavailable"));
            var context = new DefaultHttpContext();
            var request = CreateValidRequest();

            var result = await LoggingEndpoints.CreateLogAsync(
                request,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
            loggingService.Verify(x => x.Log(It.IsAny<ClientLogViewModel>()), Times.Once);
            emailService.Verify(
                x => x.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<List<string>>(),
                    It.IsAny<bool>(),
                    It.IsAny<List<FileAttachmentViewModel>?>()),
                Times.Never);
            applicationInsightsService.Verify(
                x => x.TrackTelemetryHealthAsync(
                    "ClientLogs.PersistenceFailed",
                    It.IsAny<IReadOnlyDictionary<string, string>>()),
                Times.Once);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenAppInsightsConnectionStringMissingErrorCode_SendsAlertEmail()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            configuration.Setup(x => x["Notifications:SystemSenderEmail"]).Returns("portal@atwell.com");
            configuration.Setup(x => x["EmailConfig:AdminEmail"]).Returns("portal@atwell.com");
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            var request = CreateValidRequest();
            request.Data!.ErrorCode = "ClientTelemetry.AppInsightsConnectionStringMissing";

            var result = await LoggingEndpoints.CreateLogAsync(
                request,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
            emailService.Verify(
                x => x.SendEmailAsync(
                    "portal@atwell.com",
                    It.Is<string>(subject => subject.Contains("Frontend App Insights Not Initialized")),
                    It.Is<string>(body => body.Contains("applicationInsightsConnectionString")),
                    It.Is<List<string>>(recipients => recipients.Count == 1 && recipients[0] == "portal@atwell.com"),
                    false,
                    It.IsAny<List<FileAttachmentViewModel>?>()),
                Times.Once);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenAppInsightsConnectionStringMissingErrorCodeRepeated_SendsOnlyOneAlertPerCacheWindow()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            configuration.Setup(x => x["Notifications:SystemSenderEmail"]).Returns("portal@atwell.com");
            configuration.Setup(x => x["EmailConfig:AdminEmail"]).Returns("portal@atwell.com");
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            var request = CreateValidRequest();
            request.Data!.ErrorCode = "ClientTelemetry.AppInsightsConnectionStringMissing";

            await LoggingEndpoints.CreateLogAsync(
                request,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context);

            await LoggingEndpoints.CreateLogAsync(
                request,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context);

            emailService.Verify(
                x => x.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<List<string>>(),
                    It.IsAny<bool>(),
                    It.IsAny<List<FileAttachmentViewModel>?>()),
                Times.Once);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenBreakingStatusCodeIs500OrHigher_SendsImmediateAlertEmail()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            configuration.Setup(x => x["Notifications:SystemSenderEmail"]).Returns("portal@atwell.com");
            configuration.Setup(x => x["EmailConfig:AdminEmail"]).Returns("portal@atwell.com");
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            var request = CreateValidRequest();
            request.Data!.Status = 503;
            request.Data.ErrorCode = "ServiceUnavailable";

            var result = await LoggingEndpoints.CreateLogAsync(
                request,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
            emailService.Verify(
                x => x.SendEmailAsync(
                    "portal@atwell.com",
                    It.Is<string>(subject => subject.Contains("Breaking Error 503")),
                    It.Is<string>(body => body.Contains("StatusCode: 503")),
                    It.Is<List<string>>(recipients => recipients.Count == 1 && recipients[0] == "portal@atwell.com"),
                    false,
                    It.IsAny<List<FileAttachmentViewModel>?>()),
                Times.Once);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenBreakingStatusCodeIs500OrHigherRepeated_SendsOnlyOneImmediateAlertPerCooldown()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            configuration.Setup(x => x["Notifications:SystemSenderEmail"]).Returns("portal@atwell.com");
            configuration.Setup(x => x["EmailConfig:AdminEmail"]).Returns("portal@atwell.com");
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            var request = CreateValidRequest();
            request.Data!.Status = 500;
            request.Data.ErrorCode = "ServerFailure";

            await LoggingEndpoints.CreateLogAsync(
                request,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context);

            await LoggingEndpoints.CreateLogAsync(
                request,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context);

            emailService.Verify(
                x => x.SendEmailAsync(
                    It.IsAny<string>(),
                    It.Is<string>(subject => subject.Contains("Breaking Error 500")),
                    It.IsAny<string>(),
                    It.IsAny<List<string>>(),
                    It.IsAny<bool>(),
                    It.IsAny<List<FileAttachmentViewModel>?>()),
                Times.Once);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenEnvironmentIsDevelopment_DoesNotSendImmediateAlertEmail()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            configuration.Setup(x => x["Notifications:SystemSenderEmail"]).Returns("portal@atwell.com");
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            var hostEnvironment = new Mock<IWebHostEnvironment>();
            hostEnvironment.SetupGet(x => x.EnvironmentName).Returns(Environments.Development);
            var request = CreateValidRequest();
            request.Data!.Status = 500;
            request.Data.ErrorCode = "ServerFailure";

            var result = await LoggingEndpoints.CreateLogAsync(
                request,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context,
                hostEnvironment.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
            emailService.Verify(
                x => x.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<List<string>>(),
                    It.IsAny<bool>(),
                    It.IsAny<List<FileAttachmentViewModel>?>()),
                Times.Never);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenEnvironmentIsDevelopment_DoesNotSendAppInsightsMissingAlertEmail()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            configuration.Setup(x => x["Notifications:SystemSenderEmail"]).Returns("portal@atwell.com");
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            var hostEnvironment = new Mock<IWebHostEnvironment>();
            hostEnvironment.SetupGet(x => x.EnvironmentName).Returns(Environments.Development);
            var request = CreateValidRequest();
            request.Data!.ErrorCode = "ClientTelemetry.AppInsightsConnectionStringMissing";

            var result = await LoggingEndpoints.CreateLogAsync(
                request,
                loggingService.Object,
                applicationInsightsService.Object,
                emailService.Object,
                memoryCache,
                configuration.Object,
                logger.Object,
                context,
                hostEnvironment.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
            emailService.Verify(
                x => x.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<List<string>>(),
                    It.IsAny<bool>(),
                    It.IsAny<List<FileAttachmentViewModel>?>()),
                Times.Never);
        }

        private static CreateBreakingClientLogRequest CreateValidRequest()
        {
            return new CreateBreakingClientLogRequest
            {
                Level = "error",
                Message = "Breaking failure",
                Data = new BreakingClientLogDataRequest
                {
                    IsBreaking = true,
                    Category = "http",
                    SessionId = "session-1",
                    Source = "credentials-interceptor",
                    TraceId = "trace-1",
                    TimestampUtc = 1730000000000,
                    Breadcrumbs =
                    [
                        new BreakingClientBreadcrumbRequest
                        {
                            ActionName = "Loaded Dashboard",
                            ActionType = "navigate",
                            Feature = "support",
                            OperationName = "Support.Diagnostics.LoadRecent",
                            Route = "/support/admin",
                            TimestampUtc = 1730000000000,
                            TraceId = "trace-1"
                        },
                        new BreakingClientBreadcrumbRequest
                        {
                            ActionName = "Clicked Retry",
                            ActionType = "click",
                            Feature = "support",
                            OperationName = "Support.Diagnostics.LoadRecent",
                            Route = "/support/admin",
                            TimestampUtc = 1730000001000,
                            TraceId = "trace-1"
                        }
                    ],
                    SuppressedDuplicateCount = 0
                }
            };
        }
    }
}
