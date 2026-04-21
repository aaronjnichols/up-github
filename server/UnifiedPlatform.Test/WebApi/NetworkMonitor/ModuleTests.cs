using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using UnifiedPlatform.Common.Configuration;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.ProjectLocator.Common.Contracts.V1;
using UnifiedPlatform.WebApi.Modules;
using UnifiedPlatform.WebApi.Modules.NetworkMonitor;
using UnifiedPlatform.WebApi.Modules.NetworkMonitor.Security;
using UnifiedPlatform.WebApi.Modules.NetworkMonitor.Services;

namespace UnifiedPlatform.Test.WebApi.NetworkMonitor;

[TestClass]
public class ModuleTests
{
    private const string UserGroup = "NETWORKMONITOR_USER";
    private const string AdminGroup = "NETWORKMONITOR_ADMIN";

    [TestMethod]
    public void Configure_WhenCollectorEndpointsEnabled_MapsExpectedAuthorizationMetadata()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped(_ => Mock.Of<INetworkMonitorCollectorService>());
        builder.Services.AddSingleton(CreateConfigurationService(true));
        var app = builder.Build();

        new Module().Configure(app);

        var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(x => x.Endpoints).OfType<RouteEndpoint>().ToList();

        AssertEndpointRequiresPolicy(endpoints, "GET", "/network-monitor/collectors", NetworkMonitorAuthorizationPolicies.NetworkMonitorUserVerification);
        AssertEndpointRequiresPolicy(endpoints, "GET", "/network-monitor/collectors/{collectorIdentifier}", NetworkMonitorAuthorizationPolicies.NetworkMonitorUserVerification);
        AssertEndpointRequiresPolicy(endpoints, "POST", "/network-monitor/collectors/agent/register", NetworkMonitorAuthorizationPolicies.NetworkMonitorBootstrapKey);
        AssertEndpointDoesNotRequirePolicy(endpoints, "POST", "/network-monitor/collectors/agent/heartbeat", NetworkMonitorAuthorizationPolicies.NetworkMonitorBootstrapKey);
    }

    [TestMethod]
    public async Task NetworkMonitorBootstrapKeyPolicy_WhenHeaderMatches_Succeeds()
    {
        var builder = WebApplication.CreateBuilder();
        var moduleSecurityService = CreateModuleSecurityServiceMock();
        var configurationService = CreateConfigurationService(true);
        var httpContextAccessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext()
        };
        httpContextAccessor.HttpContext.Request.Headers[NetworkMonitorHeaderNames.BootstrapKey] = "bootstrap-key";
        builder.Services.AddSingleton<IHttpContextAccessor>(httpContextAccessor);
        builder.Services.AddSingleton(configurationService);

        new Module().Initialize(builder, configurationService, moduleSecurityService.Object);

        await using var serviceProvider = builder.Services.BuildServiceProvider();
        var authorizationService = serviceProvider.GetRequiredService<IAuthorizationService>();

        var result = await authorizationService.AuthorizeAsync(
            new ClaimsPrincipal(new ClaimsIdentity()),
            httpContextAccessor.HttpContext,
            NetworkMonitorAuthorizationPolicies.NetworkMonitorBootstrapKey);

        Assert.IsTrue(result.Succeeded);
    }

    [TestMethod]
    public async Task NetworkMonitorAdminPolicy_WhenPrincipalHasOnlyUserRole_Fails()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddHttpContextAccessor();
        var moduleSecurityService = CreateModuleSecurityServiceMock();
        var configurationService = CreateConfigurationService(true);
        builder.Services.AddSingleton(configurationService);

        new Module().Initialize(builder, configurationService, moduleSecurityService.Object);

        await using var serviceProvider = builder.Services.BuildServiceProvider();
        var authorizationService = serviceProvider.GetRequiredService<IAuthorizationService>();

        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, UserGroup)], "Test"));
        var result = await authorizationService.AuthorizeAsync(
            principal,
            new DefaultHttpContext { RequestServices = serviceProvider },
            NetworkMonitorAuthorizationPolicies.NetworkMonitorAdminVerification);

        Assert.IsFalse(result.Succeeded);
    }

    private static IConfigurationService CreateConfigurationService(bool endpointsEnabled)
    {
        var configurationService = new Mock<IConfigurationService>();
        configurationService.SetupGet(x => x.NetworkMonitorConfig).Returns(new NetworkMonitorConfig
        {
            CollectorBootstrapKey = "bootstrap-key",
            DefaultHeartbeatIntervalSeconds = 60,
            DefaultOfflineThresholdSeconds = 300,
            CollectorEndpointsEnabled = endpointsEnabled
        });

        return configurationService.Object;
    }

    private static Mock<IModuleSecurityService> CreateModuleSecurityServiceMock()
    {
        var moduleSecurityService = new Mock<IModuleSecurityService>();
        moduleSecurityService
            .Setup(x => x.GetSecurityGroupsAsync("NetworkMonitor", It.IsAny<string>()))
            .ReturnsAsync((string _, string roleType) =>
            {
                var values = roleType == ModuleRoleType.Admin.Name ? new[] { AdminGroup } : new[] { UserGroup };
                return Result.Success<IEnumerable<string>>(values);
            });

        return moduleSecurityService;
    }

    private static void AssertEndpointRequiresPolicy(IEnumerable<RouteEndpoint> endpoints, string httpMethod, string routePattern, string expectedPolicy)
    {
        var matchingEndpoints = GetMatchingEndpoints(endpoints, httpMethod, routePattern);
        Assert.IsTrue(matchingEndpoints.Any(endpoint =>
            endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Any(a => a.Policy == expectedPolicy)));
    }

    private static void AssertEndpointDoesNotRequirePolicy(IEnumerable<RouteEndpoint> endpoints, string httpMethod, string routePattern, string expectedPolicy)
    {
        var matchingEndpoints = GetMatchingEndpoints(endpoints, httpMethod, routePattern);
        Assert.IsFalse(matchingEndpoints.Any(endpoint =>
            endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Any(a => a.Policy == expectedPolicy)));
    }

    private static IEnumerable<RouteEndpoint> GetMatchingEndpoints(IEnumerable<RouteEndpoint> endpoints, string httpMethod, string routePattern)
    {
        return endpoints.Where(e =>
            (string.Equals(e.RoutePattern.RawText, routePattern, StringComparison.OrdinalIgnoreCase)
             || string.Equals(e.RoutePattern.RawText, routePattern.TrimStart('/'), StringComparison.OrdinalIgnoreCase)
             || (e.DisplayName?.Contains($"{httpMethod} {routePattern}", StringComparison.OrdinalIgnoreCase) ?? false)
             || (e.DisplayName?.Contains($"{httpMethod} {routePattern.TrimStart('/')}", StringComparison.OrdinalIgnoreCase) ?? false))
            && e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Contains(httpMethod, StringComparer.OrdinalIgnoreCase) == true);
    }
}
