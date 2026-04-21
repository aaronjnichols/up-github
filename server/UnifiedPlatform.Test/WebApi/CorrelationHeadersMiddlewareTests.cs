using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using UnifiedPlatform.WebApi.Middleware;

namespace UnifiedPlatform.Test.WebApi
{
    [TestClass]
    public class CorrelationHeadersMiddlewareTests
    {
        [TestMethod]
        public async Task InvokeAsync_WhenHeadersMissing_AddsTraceparentAndRequestId()
        {
            var context = new DefaultHttpContext
            {
                TraceIdentifier = "request-123"
            };
            var middleware = new CorrelationHeadersMiddleware(nextContext => nextContext.Response.WriteAsync("ok"));
            using var activity = new Activity("request");
            activity.SetIdFormat(ActivityIdFormat.W3C);
            activity.Start();

            await middleware.InvokeAsync(context);

            Assert.AreEqual(activity.Id, context.Response.Headers["traceparent"].ToString());
            Assert.AreEqual("request-123", context.Response.Headers["request-id"].ToString());
        }

        [TestMethod]
        public async Task InvokeAsync_WhenHeadersAlreadySet_DoesNotOverwriteValues()
        {
            var context = new DefaultHttpContext
            {
                TraceIdentifier = "request-123"
            };
            context.Response.Headers["traceparent"] = "existing-traceparent";
            context.Response.Headers["request-id"] = "existing-request-id";
            var middleware = new CorrelationHeadersMiddleware(nextContext => nextContext.Response.WriteAsync("ok"));
            using var activity = new Activity("request");
            activity.SetIdFormat(ActivityIdFormat.W3C);
            activity.Start();

            await middleware.InvokeAsync(context);

            Assert.AreEqual("existing-traceparent", context.Response.Headers["traceparent"].ToString());
            Assert.AreEqual("existing-request-id", context.Response.Headers["request-id"].ToString());
        }

        [TestMethod]
        public async Task InvokeAsync_WhenNoActivityCurrent_AddsRequestIdOnly()
        {
            var context = new DefaultHttpContext
            {
                TraceIdentifier = "request-321"
            };
            var middleware = new CorrelationHeadersMiddleware(nextContext => nextContext.Response.WriteAsync("ok"));

            await middleware.InvokeAsync(context);

            Assert.IsFalse(context.Response.Headers.ContainsKey("traceparent"));
            Assert.AreEqual("request-321", context.Response.Headers["request-id"].ToString());
        }

        [TestMethod]
        public async Task InvokeAsync_WhenInboundRequestIdExists_UsesInboundRequestId()
        {
            var context = new DefaultHttpContext
            {
                TraceIdentifier = "trace-identifier-fallback"
            };
            context.Request.Headers["x-request-id"] = "gateway-request-id-123";
            var middleware = new CorrelationHeadersMiddleware(nextContext => nextContext.Response.WriteAsync("ok"));

            await middleware.InvokeAsync(context);

            Assert.AreEqual("gateway-request-id-123", context.Response.Headers["request-id"].ToString());
        }

        [TestMethod]
        public async Task InvokeAsync_WhenMultipleInboundRequestHeadersExist_PrefersRequestIdHeader()
        {
            var context = new DefaultHttpContext
            {
                TraceIdentifier = "trace-identifier-fallback"
            };
            context.Request.Headers["request-id"] = "primary-request-id";
            context.Request.Headers["x-request-id"] = "secondary-request-id";
            context.Request.Headers["x-correlation-id"] = "tertiary-request-id";
            var middleware = new CorrelationHeadersMiddleware(nextContext => nextContext.Response.WriteAsync("ok"));

            await middleware.InvokeAsync(context);

            Assert.AreEqual("primary-request-id", context.Response.Headers["request-id"].ToString());
        }
    }
}
