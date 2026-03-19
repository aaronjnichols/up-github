using Microsoft.AspNetCore.Authorization;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Middleware;
using UnifiedPlatform.WebApi.Modules.Support.Security;
using UnifiedPlatform.WebApi.Modules.Support.Services;

namespace UnifiedPlatform.WebApi.Modules.Support;

public class Module : BaseModule
{
    public override string RootPath => "/support";
    public override string ModuleCode => "Support";
    public override string DisplayName => "Support Center";
    public override ModuleRoleType[] RoleTypes => [ModuleRoleType.User, ModuleRoleType.Admin];

    public override void Initialize(
        IHostApplicationBuilder builder,
        IConfigurationService configurationService,
        IModuleSecurityService moduleSecurityService)
    {
        base.Initialize(builder, configurationService, moduleSecurityService);

        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy(SupportAuthorizationPolicies.SupportModuleUser,
                policy => policy.RequireAssertion(context =>
                    HasSupportClaim(context, "SUPPORT_USER")
                    || HasSupportClaim(context, "SUPPORT_ADMIN")));
            options.AddPolicy(SupportAuthorizationPolicies.SupportModuleAdminOnly, policy =>
                policy.RequireAssertion(context => HasSupportClaim(context, "SUPPORT_ADMIN")));
        });

        builder.Services.AddScoped<ISupportArticleService, SupportArticleService>();
        builder.Services.AddScoped<IErrorCodeLookupService, ErrorCodeLookupService>();
        builder.Services.AddScoped<ITrendingService, TrendingService>();
        builder.Services.AddScoped<ITrendingAnalysisService, TrendingAnalysisService>();
    }

    public override void Configure(WebApplication app)
    {
        Endpoints.SupportArticleEndpoints.Map(app, RootPath);
        Endpoints.ErrorCodeMappingEndpoints.Map(app, RootPath);
        Endpoints.TrendingEndpoints.Map(app, RootPath);
    }

    private static bool HasSupportClaim(AuthorizationHandlerContext context, string claim)
    {
        if (context.Resource is not HttpContext httpContext)
        {
            return false;
        }

        if (!httpContext.Items.TryGetValue(ClaimsMiddleware.HttpContextClaimsKey, out var claimsValue))
        {
            return false;
        }

        if (claimsValue is not List<string> claims)
        {
            return false;
        }

        return claims.Contains(claim, StringComparer.OrdinalIgnoreCase);
    }
}
