using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DocumentProcessor.Security;
using UnifiedPlatform.WebApi.Modules.DocumentProcessor.Services;
using UnifiedPlatform.WebApi.Modules.DocumentProcessor.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DocumentProcessor.Endpoints
{
    public static class DocumentGroups
    {
        public static void AddDocumentGroupEndpoints(this WebApplication app, IModule module)
        {
            var group = app.MapGroup(UrlExtensions.CombineUrlPath(module.RootPath, "/document-groups"))
                .WithTags("DocumentGroups");

            group.MapGet("/", GetDocumentGroups)
                .WithName("GetDocumentGroups")
                .WithSummary("Get all accessible document groups")
                .Produces<List<DocumentGroupResponse>>(StatusCodes.Status200OK)
                .RequireAuthorization(DocumentProcessorAuthorizationPolicies.DocumentProcessorUserVerification);

            group.MapGet("/{code}", GetDocumentGroup)
                .WithName("GetDocumentGroup")
                .WithSummary("Get a document group by code")
                .Produces<DocumentGroupResponse>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(DocumentProcessorAuthorizationPolicies.DocumentProcessorUserVerification);

            group.MapGet("/{code}/documents", GetDocuments)
                .WithName("GetDocuments")
                .WithSummary("Get documents for a document group")
                .Produces<List<DocumentResponse>>(StatusCodes.Status200OK)
                .RequireAuthorization(DocumentProcessorAuthorizationPolicies.DocumentProcessorAdminVerification);

            group.MapPost("/", CreateDocumentGroup)
                .WithName("CreateDocumentGroup")
                .WithSummary("Create a new document group")
                .Accepts<CreateDocumentGroupRequest>("application/json")
                .Produces<DocumentGroupResponse>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status400BadRequest)
                .RequireAuthorization(DocumentProcessorAuthorizationPolicies.DocumentProcessorAdminVerification);

            group.MapPut("/{code}", UpdateDocumentGroup)
                .WithName("UpdateDocumentGroup")
                .WithSummary("Update an existing document group")
                .Accepts<UpdateDocumentGroupRequest>("application/json")
                .Produces<DocumentGroupResponse>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status400BadRequest)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(DocumentProcessorAuthorizationPolicies.DocumentProcessorAdminVerification);

            group.MapDelete("/{code}", DeleteDocumentGroup)
                .WithName("DeleteDocumentGroup")
                .WithSummary("Delete a document group")
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(DocumentProcessorAuthorizationPolicies.DocumentProcessorAdminVerification);

            group.MapDelete("/{code}/documents/{documentId}", DeleteDocument)
                .WithName("DeleteDocument")
                .WithSummary("Delete a document and its associated blob assets")
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(DocumentProcessorAuthorizationPolicies.DocumentProcessorAdminVerification);

            group.MapPost("/{code}/files", UploadFiles)
                .WithName("UploadFiles")
                .WithSummary("Upload files to a document group")
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status400BadRequest)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(DocumentProcessorAuthorizationPolicies.DocumentProcessorAdminVerification);

            group.MapPost("/{code}/finalize", FinalizeDocumentGroup)
                .WithName("FinalizeDocumentGroup")
                .WithSummary("Finalize a document group")
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(DocumentProcessorAuthorizationPolicies.DocumentProcessorAdminVerification);
        }

        private static async Task<IResult> GetDocumentGroups(
            IDocumentGroupService documentGroupService,
            HttpContext context)
        {
            var result = await documentGroupService.GetAccessibleDocumentGroups();
            return Results.Ok(result);
        }

        private static async Task<IResult> GetDocumentGroup(
            Guid code,
            IDocumentGroupService documentGroupService)
        {
            var result = await documentGroupService.GetDocumentGroup(code);
            return result != null ? Results.Ok(result) : Results.NotFound();
        }

        private static async Task<IResult> GetDocuments(
            Guid code,
            IDocumentGroupService documentGroupService)
        {
            var result = await documentGroupService.GetDocuments(code);
            return Results.Ok(result);
        }

        private static async Task<IResult> CreateDocumentGroup(
            [FromBody] CreateDocumentGroupRequest request,
            IDocumentGroupService documentGroupService)
        {
            if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Description))
            {
                return Error.Validation("Name and Description are required.").ToProblemResult();
            }

            var result = await documentGroupService.CreateDocumentGroup(request);
            return Results.Ok(result);
        }

        private static async Task<IResult> UpdateDocumentGroup(
            Guid code,
            [FromBody] UpdateDocumentGroupRequest request,
            IDocumentGroupService documentGroupService)
        {
            if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Description))
            {
                return Error.Validation("Name and Description are required.").ToProblemResult();
            }

            var result = await documentGroupService.UpdateDocumentGroup(code, request);
            return result != null ? Results.Ok(result) : Results.NotFound();
        }

        private static async Task<IResult> DeleteDocumentGroup(
            Guid code,
            IDocumentGroupService documentGroupService)
        {
            var success = await documentGroupService.DeleteDocumentGroup(code);
            return success ? Results.Ok() : Results.NotFound();
        }

        private static async Task<IResult> DeleteDocument(
            Guid code,
            int documentId,
            IDocumentGroupService documentGroupService)
        {
            var success = await documentGroupService.DeleteDocument(code, documentId);
            return success ? Results.Ok() : Results.NotFound();
        }

        private static async Task<IResult> UploadFiles(
            Guid code,
            HttpRequest request,
            IDocumentGroupService documentGroupService)
        {
            if (!request.HasFormContentType)
            {
                return Error.Validation("Invalid form content type.").ToProblemResult();
            }

            var form = await request.ReadFormAsync();
            var files = form.Files;

            if (files.Count == 0)
            {
                return Error.Validation("No files uploaded.").ToProblemResult();
            }

            var success = await documentGroupService.UploadFiles(code, files);
            return success ? Results.Ok() : Results.NotFound();
        }

        private static async Task<IResult> FinalizeDocumentGroup(
            Guid code,
            IDocumentGroupService documentGroupService)
        {
            var success = await documentGroupService.FinalizeDocumentGroup(code);
            return success ? Results.Ok() : Results.NotFound();
        }
    }
}
