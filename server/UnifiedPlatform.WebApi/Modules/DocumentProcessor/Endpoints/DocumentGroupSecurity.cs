using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DocumentProcessor.Security;
using UnifiedPlatform.WebApi.Modules.DocumentProcessor.Services;
using UnifiedPlatform.WebApi.Modules.DocumentProcessor.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DocumentProcessor.Endpoints
{
    public static class DocumentGroupSecurity
    {
        public static void AddDocumentGroupSecurityEndpoints(this WebApplication app, IModule module)
        {
            var group = app.MapGroup(UrlExtensions.CombineUrlPath(module.RootPath, "/document-groups/{documentGroupId:int}/security"))
                .WithTags("DocumentGroupSecurity");

            group.MapGet("/", GetSecurityGroups)
                .WithName("GetDocumentGroupSecurityGroups")
                .WithSummary("Get security groups for a document group")
                .Produces<List<DocumentGroupSecurityGroupResponse>>(StatusCodes.Status200OK)
                .RequireAuthorization(DocumentProcessorAuthorizationPolicies.DocumentProcessorAdminVerification);

            group.MapPost("/", CreateSecurityGroup)
                .WithName("CreateDocumentGroupSecurityGroup")
                .WithSummary("Add a security group to a document group")
                .Accepts<DocumentGroupSecurityGroupSubmission>("application/json")
                .Produces<DocumentGroupSecurityGroupResponse>(StatusCodes.Status201Created)
                .RequireAuthorization(DocumentProcessorAuthorizationPolicies.DocumentProcessorAdminVerification);

            group.MapPut("/{id:int}", UpdateSecurityGroup)
                .WithName("UpdateDocumentGroupSecurityGroup")
                .WithSummary("Update a security group")
                .Accepts<DocumentGroupSecurityGroupSubmission>("application/json")
                .Produces(StatusCodes.Status204NoContent)
                .RequireAuthorization(DocumentProcessorAuthorizationPolicies.DocumentProcessorAdminVerification);

            group.MapDelete("/{id:int}", DeleteSecurityGroup)
                .WithName("DeleteDocumentGroupSecurityGroup")
                .WithSummary("Delete a security group")
                .Produces(StatusCodes.Status204NoContent)
                .RequireAuthorization(DocumentProcessorAuthorizationPolicies.DocumentProcessorAdminVerification);
        }

        private static async Task<IResult> GetSecurityGroups(
            int documentGroupId,
            IDocumentGroupSecurityService securityService)
        {
            var groups = await securityService.GetSecurityGroupsForDocumentGroupAsync(documentGroupId);
            return Results.Ok(groups);
        }

        private static async Task<IResult> CreateSecurityGroup(
            int documentGroupId,
            [FromBody] DocumentGroupSecurityGroupSubmission submission,
            IDocumentGroupSecurityService securityService,
            HttpContext context)
        {
            var user = context.User.Identity?.Name ?? "Unknown";
            var created = await securityService.CreateSecurityGroupAsync(documentGroupId, submission, user);
            return Results.Created($"/document-processor/document-groups/{documentGroupId}/security/{created.Id}", created);
        }

        private static async Task<IResult> UpdateSecurityGroup(
            int documentGroupId,
            int id,
            [FromBody] DocumentGroupSecurityGroupSubmission submission,
            IDocumentGroupSecurityService securityService,
            HttpContext context)
        {
            var user = context.User.Identity?.Name ?? "Unknown";
            await securityService.UpdateSecurityGroupAsync(id, submission, user);
            return Results.NoContent();
        }

        private static async Task<IResult> DeleteSecurityGroup(
            int documentGroupId,
            int id,
            IDocumentGroupSecurityService securityService,
            HttpContext context)
        {
            var user = context.User.Identity?.Name ?? "Unknown";
            await securityService.DeleteSecurityGroupAsync(id, user);
            return Results.NoContent();
        }
    }
}
