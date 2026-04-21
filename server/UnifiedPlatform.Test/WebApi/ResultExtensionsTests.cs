using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.ExtensionMethods;

namespace UnifiedPlatform.Test.WebApi
{
    [TestClass]
    public class ResultExtensionsTests
    {
        [TestMethod]
        public async Task ToResult_WhenValidationFailure_ReturnsProblemDetailsWithErrorCode()
        {
            var result = Result.Failure<string>(Error.Validation("Invalid payload")).ToResult();

            var (statusCode, payload) = await ExecuteResultAsync(result);

            Assert.AreEqual(StatusCodes.Status400BadRequest, statusCode);
            Assert.IsTrue(payload.HasValue);
            Assert.AreEqual("Validation", payload.Value.GetProperty("title").GetString());
            Assert.AreEqual("Invalid payload", payload.Value.GetProperty("detail").GetString());
            Assert.AreEqual("Validation", payload.Value.GetProperty("errorCode").GetString());
        }

        [TestMethod]
        public async Task ToResult_WhenUnauthorizedFailure_ReturnsUnauthorizedWithoutProblemDetailsBody()
        {
            var result = Result.Failure(Error.Unauthorized("Current user is not authenticated.")).ToResult();

            var (statusCode, payload) = await ExecuteResultAsync(result);

            Assert.AreEqual(StatusCodes.Status401Unauthorized, statusCode);
            Assert.IsFalse(payload.HasValue);
        }

        private static async Task<(int StatusCode, JsonElement? Payload)> ExecuteResultAsync(IResult result)
        {
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<ILoggerFactory>(_ => LoggerFactory.Create(_ => { }));
            services.AddProblemDetails();
            context.RequestServices = services.BuildServiceProvider();

            await result.ExecuteAsync(context);

            context.Response.Body.Position = 0;

            if (context.Response.Body.Length == 0)
                return (context.Response.StatusCode, null);

            using var document = await JsonDocument.ParseAsync(context.Response.Body);
            return (context.Response.StatusCode, document.RootElement.Clone());
        }
    }
}
