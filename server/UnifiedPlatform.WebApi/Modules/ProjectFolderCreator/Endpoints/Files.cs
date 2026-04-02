using System.Text.Json;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.ProjectFolderCreatorSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Security;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator
{
    public static class FileEndpoints
    {
        public static void AddFileEndpoints(this WebApplication app)
        {
            app.MapPost("/projectfoldercreator/files", CreateFileAsync)
                .WithName("CreateFile")
                .WithSummary("Create a new file")
                .Produces<FileViewModel>(StatusCodes.Status200OK)
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification);
        }

        private static async Task<IResult> CreateFileAsync(
            HttpRequest httpRequest,
            IConfigurationService configurationService,
            Common.Services.IFileService azureFileService,
            Services.IFileService fileService)
        {
            var containerName = configurationService.ProjectFolderCreatorConfig.ContainerName;

            var form = await httpRequest.ReadFormAsync();
            var request = form["request"].FirstOrDefault();

            if (string.IsNullOrWhiteSpace(request))
                return Error.Validation("Request data is missing.").ToProblemResult();

            var createFileRequest = JsonSerializer.Deserialize<CreateFileRequest>(request, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (createFileRequest == null)
                return Error.Validation("Invalid request data.").ToProblemResult();

            var uploadedFile = form.Files[0];
            var fileContent = new FileContent
            {
                FileName = uploadedFile.FileName,
                ContentType = uploadedFile.ContentType,
            };
            using (var ms = new MemoryStream())
            {
                await uploadedFile.CopyToAsync(ms);
                fileContent.Bytes = ms.ToArray();
            }
            var attachment = await azureFileService.UploadAttachment(containerName, fileContent, null);

            var file = new ProjectFolderCreatorFile
            {
                Name = uploadedFile.FileName,
                StandardId = createFileRequest.StandardId,
                FolderId = createFileRequest.FolderId,
                FileAttachmentId = attachment.Id
            };

            var created = await fileService.CreateAsync(file);
            var viewModel = new FileViewModel
            {
                Id = created.Id,
                Name = created.Name,
                StandardId = created.StandardId,
                FolderId = created.FolderId
            };

            return Results.Ok(viewModel);
        }
    }
}
