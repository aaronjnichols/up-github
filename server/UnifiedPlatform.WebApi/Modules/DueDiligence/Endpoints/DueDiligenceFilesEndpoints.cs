using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Security;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence
{
    public static class DueDiligenceFilesEndpoints
    {
        private const string DefaultContainerName = "duediligence";

        public static void AddFilesEndpoints(this WebApplication app, IModule module)
        {
            var group = app.MapGroup("/duediligence/files")
                .WithTags("Due Diligence - Files")
                .RequireAuthorization(DueDiligenceAuthorizationPolicies.DueDiligenceUserVerification);

            group.MapGet("", () => Results.Ok("Due Diligence Files API is operational."))
                .WithName("GetFilesStatus");

            group.MapGet("/{id:int}", GetAttachmentAsync)
                .WithName("GetFileAttachment")
                .Produces<FileAttachmentViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            group.MapGet("/{id:int}/download", DownloadAttachmentAsync)
                .WithName("DownloadFileAttachment")
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            group.MapPost("", UploadAttachmentAsync)
                .WithName("UploadFileAttachment")
                .Produces<FileAttachmentViewModel>(StatusCodes.Status201Created)
                .Produces(StatusCodes.Status400BadRequest);

            group.MapPut("/{id:int}", UpdateAttachmentAsync)
                .WithName("UpdateFileAttachment")
                .Produces<FileAttachmentViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            group.MapDelete("/{id:int}", DeleteAttachmentAsync)
                .WithName("DeleteFileAttachment")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound);
        }

        public static async Task<IResult> GetAttachmentAsync(int id, IFileService fileService)
        {
            var attachment = await fileService.GetAttachment(id);
            return attachment == null ? Results.NotFound() : Results.Ok(attachment);
        }

        public static async Task<IResult> DownloadAttachmentAsync(int id, string? containerName, IFileService fileService)
        {
            var file = await fileService.DownloadAttachment(containerName ?? DefaultContainerName, id);
            return file == null ? Results.NotFound() : Results.File(file.Bytes.ToArray(), file.ContentType, file.FileName);
        }

        public static async Task<IResult> UploadAttachmentAsync(HttpRequest request, IFileService fileService)
        {
            if (!request.HasFormContentType)
            {
                return Error.Validation("Request must be a form-data request.").ToProblemResult();
            }

            var form = await request.ReadFormAsync();
            var file = form.Files.GetFile("file");

            if (file == null)
            {
                return Error.Validation("No file was uploaded.").ToProblemResult();
            }

            var containerName = form.TryGetValue("containerName", out var name) ? name.ToString() : DefaultContainerName;

            using var ms = new MemoryStream();
            await file.CopyToAsync(ms);

            var fileContent = new FileContent
            {
                FileName = file.FileName,
                ContentType = file.ContentType,
                Bytes = ms.ToArray()
            };

            var attachment = await fileService.UploadAttachment(containerName, fileContent, null);
            return Results.Created($"/duediligence/files/{attachment.Id}", attachment);
        }

        public static async Task<IResult> UpdateAttachmentAsync(int id, HttpRequest request, IFileService fileService)
        {
            if (!request.HasFormContentType)
            {
                return Error.Validation("Request must be a form-data request.").ToProblemResult();
            }

            var form = await request.ReadFormAsync();
            var file = form.Files.GetFile("file");

            if (file == null)
            {
                return Error.Validation("No file was uploaded.").ToProblemResult();
            }

            var containerName = form.TryGetValue("containerName", out var name) ? name.ToString() : DefaultContainerName;

            using var ms = new MemoryStream();
            await file.CopyToAsync(ms);

            var fileContent = new FileContent
            {
                FileName = file.FileName,
                ContentType = file.ContentType,
                Bytes = ms.ToArray()
            };

            var attachment = await fileService.UpdateAttachment(containerName, id, fileContent, null);
            return attachment == null ? Results.NotFound() : Results.Ok(attachment);
        }

        public static async Task<IResult> DeleteAttachmentAsync(int id, string? containerName, IFileService fileService)
        {
            var success = await fileService.DeleteAttachment(containerName ?? DefaultContainerName, id);
            return success ? Results.NoContent() : Results.NotFound();
        }
    }
}
