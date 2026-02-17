using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Negotiate;

namespace UnifiedPlatform.WebApi.Extensions
{
    public static class NegotiateAuthenticationExtensions
    {
        public static AuthenticationBuilder AddNegotiateAuthenticationWithLogging(this IServiceCollection services)
        {
            return services.AddAuthentication(NegotiateDefaults.AuthenticationScheme)
                .AddNegotiate(options => options.Events = CreateEvents());
        }

        private static NegotiateEvents CreateEvents()
        {
            return new NegotiateEvents
            {
                OnAuthenticationFailed = context =>
                {
                    var logger = CreateLogger(context.HttpContext);
                    var request = context.HttpContext.Request;
                    var authHeader = request.Headers.Authorization.ToString();
                    var authSchemePrefix = authHeader.Length > 10 ? authHeader[..10] : authHeader;

                    logger.LogWarning(
                        "Negotiate authentication failed. TraceId={TraceId}, Error={Error}, ErrorType={ErrorType}, AuthHeaderPrefix={AuthHeaderPrefix}, Method={Method}, Path={Path}, RemoteIp={RemoteIp}, UserAgent={UserAgent}",
                        context.HttpContext.TraceIdentifier,
                        context.Exception?.Message ?? "Unknown",
                        context.Exception?.GetType().Name ?? "Unknown",
                        authSchemePrefix,
                        request.Method,
                        request.Path.Value ?? string.Empty,
                        context.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown",
                        request.Headers.UserAgent.ToString()
                    );

                    return Task.CompletedTask;
                },
                OnChallenge = context =>
                {
                    var logger = CreateLogger(context.HttpContext);
                    var request = context.HttpContext.Request;

                    logger.LogInformation(
                        "Negotiate challenge issued. TraceId={TraceId}, HasAuthorizationHeader={HasAuth}, Method={Method}, Path={Path}, RemoteIp={RemoteIp}",
                        context.HttpContext.TraceIdentifier,
                        request.Headers.ContainsKey("Authorization"),
                        request.Method,
                        request.Path.Value ?? string.Empty,
                        context.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown"
                    );

                    return Task.CompletedTask;
                },
                OnAuthenticated = context =>
                {
                    var logger = CreateLogger(context.HttpContext);

                    logger.LogDebug(
                        "Negotiate authentication succeeded. TraceId={TraceId}, AuthType={AuthType}, User={User}",
                        context.HttpContext.TraceIdentifier,
                        context.Principal?.Identity?.AuthenticationType ?? "Unknown",
                        context.Principal?.Identity?.Name ?? "Unknown"
                    );

                    return Task.CompletedTask;
                }
            };
        }

        private static ILogger CreateLogger(HttpContext context)
        {
            return context.RequestServices
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("NegotiateAuthentication");
        }
    }
}
