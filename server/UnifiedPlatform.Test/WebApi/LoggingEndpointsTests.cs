using System.Security.Claims;
using System.Text.Json;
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
            context.Request.Method = "POST";
            context.Request.Path = "/logs";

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
            Assert.AreEqual("Test User", data.DisplayName);
            Assert.AreEqual("user-1", data.UserId);
            Assert.IsNull(data.AdditionalData);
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
        public async Task CreateLogAsync_WhenNormalizedRouteIsMissing_ResolvesRouteFromUrl()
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
            var request = CreateValidRequest();
            request.Data!.NormalizedRoute = null;
            request.Data.Url = "https://portal.atwell.com/taskTracker/board/42?tab=overview#pane";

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
            Assert.IsNotNull(capturedLog);
            Assert.IsInstanceOfType(capturedLog.Data, typeof(BreakingClientLogDataRequest));

            var data = (BreakingClientLogDataRequest)capturedLog.Data!;
            Assert.AreEqual("/taskTracker/board/42", data.NormalizedRoute);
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
            context.User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    [new Claim(ClaimTypes.Name, "AHI\\test.user")],
                    "test"));
            context.Request.Method = "POST";
            context.Request.Path = "/logs";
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
                    It.Is<string>(body =>
                        body.Contains("applicationInsightsConnectionString")
                        && body.Contains("TraceId: trace-1")
                        && body.Contains("Source: credentials-interceptor")),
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
            context.User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    [new Claim(ClaimTypes.Name, "AHI\\test.user")],
                    "test"));
            context.Request.Method = "POST";
            context.Request.Path = "/logs";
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
                    It.Is<string>(body =>
                        body.Contains("StatusCode: 503")
                        && body.Contains("TraceId: trace-1")
                        && body.Contains("RequestId: unknown")),
                    It.Is<List<string>>(recipients => recipients.Count == 1 && recipients[0] == "portal@atwell.com"),
                    false,
                    It.IsAny<List<FileAttachmentViewModel>?>()),
                Times.Once);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenBreakingErrorIsTestFlow_PrefixesImmediateAlertEmailSubjectWithTest()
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
            context.User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    [new Claim(ClaimTypes.Name, "AHI\\test.user")],
                    "test"));
            context.Request.Method = "POST";
            context.Request.Path = "/logs";

            var request = CreateValidRequest();
            request.Data!.Status = 500;
            request.Data.ErrorCode = "ServerFailure";
            request.Data.Source = "demo-module-full-test-frontend";
            request.Data.OperationName = "Demo.ErrorSystemTest.FrontendRuntime";
            request.Data.AdditionalData = new Dictionary<string, JsonElement>
            {
                ["scenario"] = JsonSerializer.SerializeToElement("frontend-runtime-full-system-test"),
                ["testType"] = JsonSerializer.SerializeToElement("frontend-runtime")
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
            emailService.Verify(
                x => x.SendEmailAsync(
                    "portal@atwell.com",
                    It.Is<string>(subject => subject.Contains("Breaking Error 500") && !subject.Contains("[TEST]")),
                    It.Is<string>(body => body.Contains("demo-module-full-test-frontend") && body.Contains("Demo.ErrorSystemTest.FrontendRuntime")),
                    It.Is<List<string>>(recipients => recipients.Count == 1 && recipients[0] == "portal@atwell.com"),
                    false,
                    It.IsAny<List<FileAttachmentViewModel>?>()),
                Times.Once);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenDisplayNameIsMissing_UsesUsernameFallbackInImmediateAlertEmail()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            configuration.Setup(x => x["Notifications:SystemSenderEmail"]).Returns("portal@atwell.com");
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            context.User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    [new Claim(ClaimTypes.Name, "AHI\\test.user")],
                    "test"));
            context.Request.Method = "POST";
            context.Request.Path = "/logs";
            var request = CreateValidRequest();
            request.Data!.DisplayName = null;
            request.Data.Status = 500;
            request.Data.ErrorCode = "ServerFailure";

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
                    It.Is<string>(subject => subject.Contains("Breaking Error 500")),
                    It.Is<string>(body =>
                        body.Contains("StatusCode: 500")
                        && body.Contains("RequestId: unknown")
                        && !body.Contains("DisplayName:")),
                    It.Is<List<string>>(recipients => recipients.Count == 1 && recipients[0] == "portal@atwell.com"),
                    false,
                    It.IsAny<List<FileAttachmentViewModel>?>()),
                Times.Once);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenServerErrorContextIsProvided_IncludesServerStackTraceInImmediateAlertEmail()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            configuration.Setup(x => x["Notifications:SystemSenderEmail"]).Returns("portal@atwell.com");
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            context.User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    [new Claim(ClaimTypes.Name, "AHI\\test.user")],
                    "test"));
            context.Request.Method = "POST";
            context.Request.Path = "/logs";

            var request = CreateValidRequest();
            request.Data!.Status = 500;
            request.Data.ErrorCode = "ServerFailure";
            request.Data.AdditionalData = new Dictionary<string, JsonElement>
            {
                ["serverErrorTitle"] = JsonSerializer.SerializeToElement("Server failure"),
                ["serverErrorMessage"] = JsonSerializer.SerializeToElement("Unhandled server exception"),
                ["serverErrorDetail"] = JsonSerializer.SerializeToElement("The server failed while loading records."),
                ["serverErrorType"] = JsonSerializer.SerializeToElement("System.InvalidOperationException"),
                ["serverErrorTraceId"] = JsonSerializer.SerializeToElement("00-cccccccccccccccccccccccccccccccc-dddddddddddddddd-01"),
                ["serverErrorStackTrace"] = JsonSerializer.SerializeToElement("at Api.Controllers.DemoController.Get() in DemoController.cs:line 42")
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
            emailService.Verify(
                x => x.SendEmailAsync(
                    "portal@atwell.com",
                    It.Is<string>(subject => subject.Contains("Breaking Error 500")),
                    It.Is<string>(body =>
                        body.Contains("RequestId: unknown")
                        && body.Contains("StatusCode: 500")
                        && body.Contains("Server Error Context:")
                        && body.Contains("ServerErrorTitle: Server failure")
                        && body.Contains("ServerErrorMessage: Unhandled server exception")
                        && body.Contains("ServerErrorDetail: The server failed while loading records.")
                        && body.Contains("ServerErrorType: System.InvalidOperationException")
                        && body.Contains("ServerErrorTraceId: 00-cccccccccccccccccccccccccccccccc-dddddddddddddddd-01")
                        && body.Contains("ServerErrorStackTrace: at Api.Controllers.DemoController.Get() in DemoController.cs:line 42")),
                    It.Is<List<string>>(recipients => recipients.Count == 1 && recipients[0] == "portal@atwell.com"),
                    false,
                    It.IsAny<List<FileAttachmentViewModel>?>()),
                Times.Once);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenOnlyServerErrorDetailIsProvided_ClassifiesAsBackendAndIncludesServerErrorBlock()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            configuration.Setup(x => x["Notifications:SystemSenderEmail"]).Returns("portal@atwell.com");
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            context.User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    [new Claim(ClaimTypes.Name, "AHI\\test.user")],
                    "test"));
            context.Request.Method = "POST";
            context.Request.Path = "/logs";

            var request = CreateValidRequest();
            request.Data!.Status = 500;
            request.Data.ErrorCode = "ServerFailure";
            request.Data.AdditionalData = new Dictionary<string, JsonElement>
            {
                ["serverErrorDetail"] = JsonSerializer.SerializeToElement("Detail-only backend error payload")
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
            emailService.Verify(
                x => x.SendEmailAsync(
                    "portal@atwell.com",
                    It.Is<string>(subject => subject.Contains("Breaking Error 500")),
                    It.Is<string>(body =>
                        body.Contains("StatusCode: 500")
                        && body.Contains("RequestId: unknown")
                        && body.Contains("Server Error Context:")
                        && body.Contains("ServerErrorDetail: Detail-only backend error payload")),
                    It.Is<List<string>>(recipients => recipients.Count == 1 && recipients[0] == "portal@atwell.com"),
                    false,
                    It.IsAny<List<FileAttachmentViewModel>?>()),
                Times.Once);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenFrontendRuntimeAlertMissingServerFields_HidesServerErrorContextInImmediateAlertEmail()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            configuration.Setup(x => x["Notifications:SystemSenderEmail"]).Returns("portal@atwell.com");
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            context.User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    [new Claim(ClaimTypes.Name, "AHI\\test.user")],
                    "test"));
            context.Request.Method = "POST";
            context.Request.Path = "/logs";

            var request = CreateValidRequest();
            request.Data!.Category = "runtime";
            request.Data.Status = 500;
            request.Data.ErrorCode = "FrontendRuntimeFailure";
            request.Data.RequestId = null;
            request.Data.AdditionalData = null;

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
                    It.Is<string>(subject => subject.Contains("Breaking Error 500")),
                    It.Is<string>(body =>
                        body.Contains("StatusCode: 500")
                        && body.Contains("Category: runtime")
                        && body.Contains("RequestId: unknown")
                        && !body.Contains("ServerErrorTitle:")
                        && !body.Contains("ServerErrorStackTrace:")),
                    It.Is<List<string>>(recipients => recipients.Count == 1 && recipients[0] == "portal@atwell.com"),
                    false,
                    It.IsAny<List<FileAttachmentViewModel>?>()),
                Times.Once);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenFrontendRuntimeAlertUsesNotApplicableServerValues_HidesServerErrorContextInImmediateAlertEmail()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            configuration.Setup(x => x["Notifications:SystemSenderEmail"]).Returns("portal@atwell.com");
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            context.User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    [new Claim(ClaimTypes.Name, "AHI\\test.user")],
                    "test"));
            context.Request.Method = "POST";
            context.Request.Path = "/logs";

            var request = CreateValidRequest();
            request.Data!.Category = "runtime";
            request.Data.Status = 500;
            request.Data.ErrorCode = "FrontendRuntimeFailure";
            request.Data.RequestId = null;
            request.Data.AdditionalData = new Dictionary<string, JsonElement>
            {
                ["serverErrorTitle"] = JsonSerializer.SerializeToElement("not-applicable-frontend-runtime"),
                ["serverErrorMessage"] = JsonSerializer.SerializeToElement("not-applicable-frontend-runtime"),
                ["serverErrorDetail"] = JsonSerializer.SerializeToElement("not-applicable-frontend-runtime"),
                ["serverErrorType"] = JsonSerializer.SerializeToElement("not-applicable-frontend-runtime"),
                ["serverErrorTraceId"] = JsonSerializer.SerializeToElement("not-applicable-frontend-runtime"),
                ["serverValidationErrors"] = JsonSerializer.SerializeToElement("not-applicable-frontend-runtime"),
                ["serverErrorStackTrace"] = JsonSerializer.SerializeToElement("not-applicable-frontend-runtime")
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
            emailService.Verify(
                x => x.SendEmailAsync(
                    "portal@atwell.com",
                    It.Is<string>(subject => subject.Contains("Breaking Error 500")),
                    It.Is<string>(body =>
                        body.Contains("StatusCode: 500")
                        && body.Contains("RequestId: unknown")
                        && !body.Contains("ServerErrorTitle:")
                        && !body.Contains("ServerErrorStackTrace:")),
                    It.Is<List<string>>(recipients => recipients.Count == 1 && recipients[0] == "portal@atwell.com"),
                    false,
                    It.IsAny<List<FileAttachmentViewModel>?>()),
                Times.Once);
        }

        [TestMethod]
        public async Task CreateLogAsync_WhenRequestIdUsesHierarchicalFormat_NormalizesRequestIdInImmediateAlertEmail()
        {
            var loggingService = new Mock<ILoggingService>();
            var applicationInsightsService = new Mock<IApplicationInsightsService>();
            var emailService = new Mock<IEmailService>();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new Mock<IConfiguration>();
            configuration.Setup(x => x["Notifications:SystemSenderEmail"]).Returns("portal@atwell.com");
            var logger = new Mock<ILogger<Module>>();
            var context = new DefaultHttpContext();
            context.User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    [new Claim(ClaimTypes.Name, "AHI\\test.user")],
                    "test"));
            context.Request.Method = "POST";
            context.Request.Path = "/logs";

            var request = CreateValidRequest();
            request.Data!.Status = 500;
            request.Data.ErrorCode = "ServerFailure";
            request.Data.RequestId = "|abc123def456.789ghi.,|fallback.";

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
                    It.Is<string>(subject => subject.Contains("Breaking Error 500")),
                    It.Is<string>(body =>
                        body.Contains("RequestId: |abc123def456.789ghi.,|fallback.")),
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
                    DisplayName = "Test User",
                    SessionId = "session-1",
                    Source = "credentials-interceptor",
                    TraceId = "trace-1",
                    TimestampUtc = 1730000000000,
                    UserId = "user-1",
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

