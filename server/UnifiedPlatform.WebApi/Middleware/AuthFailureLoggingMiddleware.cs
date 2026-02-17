using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Primitives;

namespace UnifiedPlatform.WebApi.Middleware;

public class AuthFailureLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuthFailureLoggingMiddleware> _logger;

    public AuthFailureLoggingMiddleware(RequestDelegate next, ILogger<AuthFailureLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        await _next(context);

        var statusCode = context.Response.StatusCode;
        if (statusCode is not StatusCodes.Status401Unauthorized and not StatusCodes.Status403Forbidden)
            return;

        var endpoint = context.GetEndpoint();
        var authorizeMetadata = endpoint?.Metadata.GetOrderedMetadata<IAuthorizeData>() ?? [];
        var policies = authorizeMetadata
            .Select(x => x.Policy)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!)
            .ToArray();
        var schemes = authorizeMetadata
            .Select(x => x.AuthenticationSchemes)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!)
            .ToArray();
        var roles = authorizeMetadata
            .Select(x => x.Roles)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!)
            .ToArray();
        var user = context.User;

        var authHeader = context.Request.Headers.Authorization.ToString();
        var hasAuthHeader = !string.IsNullOrEmpty(authHeader);
        var authSchemePrefix = hasAuthHeader && authHeader.Length > 10
            ? authHeader[..10]
            : authHeader;
        var authTokenLength = hasAuthHeader ? authHeader.Length : 0;

        _logger.LogWarning(
            """
            Auth failure response produced. StatusCode={StatusCode}, TraceIdentifier={TraceIdentifier}, Method={Method}, Path={Path}, QueryString={QueryString}, Endpoint={Endpoint}, Policies={Policies}, Schemes={Schemes}, Roles={Roles}, IsAuthenticated={IsAuthenticated}, AuthenticationType={AuthenticationType}, UserName={UserName}, HasAuthorizationHeader={HasAuthorizationHeader}, AuthSchemePrefix={AuthSchemePrefix}, AuthTokenLength={AuthTokenLength}, RemoteIp={RemoteIp}, UserAgent={UserAgent}, Origin={Origin}, Referer={Referer}, Host={Host}, XForwardedFor={XForwardedFor}, XForwardedProto={XForwardedProto}, WWWAuthenticate={WWWAuthenticate}
            """,
            statusCode,
            context.TraceIdentifier,
            context.Request.Method,
            context.Request.Path.Value ?? string.Empty,
            context.Request.QueryString.Value ?? string.Empty,
            endpoint?.DisplayName ?? string.Empty,
            string.Join('|', policies),
            string.Join('|', schemes),
            string.Join('|', roles),
            user.Identity?.IsAuthenticated ?? false,
            user.Identity?.AuthenticationType ?? string.Empty,
            user.Identity?.Name ?? string.Empty,
            hasAuthHeader,
            authSchemePrefix,
            authTokenLength,
            context.Connection.RemoteIpAddress?.ToString() ?? "Unknown",
            GetHeaderValue(context.Request.Headers.UserAgent),
            GetHeaderValue(context.Request.Headers.Origin),
            GetHeaderValue(context.Request.Headers.Referer),
            GetHeaderValue(context.Request.Headers.Host),
            GetHeaderValue(context.Request.Headers["X-Forwarded-For"]),
            GetHeaderValue(context.Request.Headers["X-Forwarded-Proto"]),
            GetHeaderValue(context.Response.Headers.WWWAuthenticate)
        );
    }

    private static string GetHeaderValue(StringValues values)
    {
        if (StringValues.IsNullOrEmpty(values))
            return string.Empty;

        return values.ToString();
    }
}
