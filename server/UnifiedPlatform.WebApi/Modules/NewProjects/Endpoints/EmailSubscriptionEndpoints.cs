using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.NewProjects.Security;
using UnifiedPlatform.WebApi.Modules.NewProjects.Services;
using UnifiedPlatform.WebApi.Modules.NewProjects.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.NewProjects.Endpoints
{
    public static class EmailSubscriptionEndpoints
    {
        public static void AddNewProjectsEmailSubscriptionEndpoints(this WebApplication app, IModule module)
        {
            var subscriptionsPath = UrlExtensions.CombineUrlPath(module.RootPath, "/subscriptions");

            app.MapGet(subscriptionsPath, GetUserSubscriptions)
                .WithName("GetNewProjectsEmailSubscriptions")
                .WithSummary("Get email subscriptions for current user")
                .RequireAuthorization(NewProjectsAuthorizationPolicies.NewProjectsSubscriptionVerification)
                .Produces<List<EmailSubscriptionViewModel>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet($"{subscriptionsPath}/{{id}}", GetSubscriptionById)
                .WithName("GetNewProjectsEmailSubscriptionById")
                .WithSummary("Get a specific email subscription")
                .RequireAuthorization(NewProjectsAuthorizationPolicies.NewProjectsSubscriptionVerification)
                .Produces<EmailSubscriptionViewModel>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status401Unauthorized)
                .Produces<string>(StatusCodes.Status404NotFound);

            app.MapPost(subscriptionsPath, CreateSubscription)
                .WithName("CreateNewProjectsEmailSubscription")
                .WithSummary("Create a new email subscription")
                .RequireAuthorization(NewProjectsAuthorizationPolicies.NewProjectsSubscriptionVerification)
                .Produces<EmailSubscriptionViewModel>(StatusCodes.Status201Created)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapPut($"{subscriptionsPath}/{{id}}", UpdateSubscription)
                .WithName("UpdateNewProjectsEmailSubscription")
                .WithSummary("Update an existing email subscription")
                .RequireAuthorization(NewProjectsAuthorizationPolicies.NewProjectsSubscriptionVerification)
                .Produces<EmailSubscriptionViewModel>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized)
                .Produces<string>(StatusCodes.Status404NotFound);

            app.MapPatch($"{subscriptionsPath}/{{id}}/toggle", ToggleSubscriptionActive)
                .WithName("ToggleNewProjectsEmailSubscription")
                .WithSummary("Toggle subscription active/inactive status")
                .RequireAuthorization(NewProjectsAuthorizationPolicies.NewProjectsSubscriptionVerification)
                .Produces<EmailSubscriptionViewModel>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status401Unauthorized)
                .Produces<string>(StatusCodes.Status404NotFound);

            app.MapDelete($"{subscriptionsPath}/{{id}}", DeleteSubscription)
                .WithName("DeleteNewProjectsEmailSubscription")
                .WithSummary("Delete an email subscription")
                .RequireAuthorization(NewProjectsAuthorizationPolicies.NewProjectsSubscriptionVerification)
                .Produces(StatusCodes.Status204NoContent)
                .Produces<string>(StatusCodes.Status401Unauthorized)
                .Produces<string>(StatusCodes.Status404NotFound);
        }

        private static async Task<IResult> GetUserSubscriptions(
            HttpContext httpContext,
            IEmailSubscriptionService service)
        {
            var username = httpContext.User?.Identity?.Name;
            if (string.IsNullOrWhiteSpace(username))
                return Results.Unauthorized();

            var subscriptions = await service.GetUserSubscriptionsAsync(username);
            return Results.Ok(subscriptions);
        }

        private static async Task<IResult> GetSubscriptionById(
            HttpContext httpContext,
            [FromRoute] int id,
            IEmailSubscriptionService service)
        {
            var username = httpContext.User?.Identity?.Name;
            if (string.IsNullOrWhiteSpace(username))
                return Results.Unauthorized();

            var subscription = await service.GetByIdAsync(id, username);
            if (subscription == null)
                return Results.NotFound("Subscription not found");

            return Results.Ok(subscription);
        }

        private static async Task<IResult> CreateSubscription(
            HttpContext httpContext,
            [FromBody] CreateEmailSubscriptionRequest request,
            IEmailSubscriptionService service)
        {
            var username = httpContext.User?.Identity?.Name;
            if (string.IsNullOrWhiteSpace(username))
                return Results.Unauthorized();

            try
            {
                var subscription = await service.CreateAsync(request, username);
                return Results.Created($"/new-projects/subscriptions/{subscription.Id}", subscription);
            }
            catch (Exception ex)
            {
                return Results.BadRequest(ex.Message);
            }
        }

        private static async Task<IResult> UpdateSubscription(
            HttpContext httpContext,
            [FromRoute] int id,
            [FromBody] UpdateEmailSubscriptionRequest request,
            IEmailSubscriptionService service)
        {
            var username = httpContext.User?.Identity?.Name;
            if (string.IsNullOrWhiteSpace(username))
                return Results.Unauthorized();

            try
            {
                var subscription = await service.UpdateAsync(id, request, username);
                return Results.Ok(subscription);
            }
            catch (InvalidOperationException ex)
            {
                if (string.Equals(ex.Message, "Subscription not found", StringComparison.OrdinalIgnoreCase))
                {
                    return Results.NotFound(ex.Message);
                }

                return Results.BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return Results.BadRequest(ex.Message);
            }
        }

        private static async Task<IResult> ToggleSubscriptionActive(
            HttpContext httpContext,
            [FromRoute] int id,
            IEmailSubscriptionService service)
        {
            var username = httpContext.User?.Identity?.Name;
            if (string.IsNullOrWhiteSpace(username))
                return Results.Unauthorized();

            try
            {
                var subscription = await service.ToggleActiveAsync(id, username);
                return Results.Ok(subscription);
            }
            catch (InvalidOperationException ex)
            {
                return Results.NotFound(ex.Message);
            }
        }

        private static async Task<IResult> DeleteSubscription(
            HttpContext httpContext,
            [FromRoute] int id,
            IEmailSubscriptionService service)
        {
            var username = httpContext.User?.Identity?.Name;
            if (string.IsNullOrWhiteSpace(username))
                return Results.Unauthorized();

            try
            {
                await service.DeleteAsync(id, username);
                return Results.NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return Results.NotFound(ex.Message);
            }
        }
    }
}
