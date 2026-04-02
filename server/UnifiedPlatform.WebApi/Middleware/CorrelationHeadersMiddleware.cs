using System.Diagnostics;
using Microsoft.Extensions.Primitives;

namespace UnifiedPlatform.WebApi.Middleware;

public class CorrelationHeadersMiddleware
{
    private const string TraceparentHeaderName = "traceparent";
    private const string RequestIdHeaderName = "request-id";
    private static readonly string[] RequestIdHeaderCandidates = [RequestIdHeaderName, "x-request-id", "x-correlation-id"];

    private readonly RequestDelegate _next;

    public CorrelationHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        SetCorrelationHeaders(context);

        context.Response.OnStarting(() =>
        {
            SetCorrelationHeaders(context);
            return Task.CompletedTask;
        });

        await _next(context);
    }

    private static void SetCorrelationHeaders(HttpContext context)
    {
        var responseHeaders = context.Response.Headers;
        var traceparent = Activity.Current?.Id;

        if (!string.IsNullOrWhiteSpace(traceparent) && StringValues.IsNullOrEmpty(responseHeaders[TraceparentHeaderName]))
        {
            responseHeaders[TraceparentHeaderName] = traceparent;
        }

        if (StringValues.IsNullOrEmpty(responseHeaders[RequestIdHeaderName]))
        {
            responseHeaders[RequestIdHeaderName] = ResolveRequestId(context);
        }
    }

    private static string ResolveRequestId(HttpContext context)
    {
        foreach (var headerName in RequestIdHeaderCandidates)
        {
            var headerValue = context.Request.Headers[headerName];
            if (StringValues.IsNullOrEmpty(headerValue))
            {
                continue;
            }

            var value = headerValue.ToString().Trim();
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return context.TraceIdentifier;
    }
}
