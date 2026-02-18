using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Graph.Models;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Models;

namespace UnifiedPlatform.Common.Services
{
    public class FileService : IFileService
    {
        private readonly BlobServiceClient _blobServiceClient;
        private readonly ILoggingService _loggingService;
        private readonly UnifiedPlatformDataContext _unifiedPlatformDataContext;

        public FileService(
            BlobServiceClient blobServiceClient,
            ILoggingService loggingService,
            UnifiedPlatformDataContext unifiedPlatformDataContext
        )
        {
            _unifiedPlatformDataContext = unifiedPlatformDataContext;
            _blobServiceClient = blobServiceClient;
            _loggingService = loggingService;
        }

        /// <summary>
        /// Get attachment by id
        /// </summary>
        /// <param name="attachmentId"></param>
        /// <returns></returns>
        public async Task<FileAttachmentViewModel?> GetAttachment(int id)
        {
            var file = await _unifiedPlatformDataContext.FileAttachments.FindAsync(id);

            if (file == null)
                return null;

            return ToViewModel(file);
        }

        public async Task<FileContent?> DownloadAttachment(string containerName, int id)
        {
            var file = await GetAttachment(id);

            if (file == null)
                return null;

            var blobClient = _blobServiceClient.GetBlobContainerClient(containerName).GetBlobClient(file.UniqueId.ToString());
            var content = await blobClient.DownloadContentAsync();

            return new FileContent
            {
                FileName = file.FileName,
                ContentType = file.ContentType,
                Bytes = content.Value.Content.ToArray()
            };
        }

        public async Task<FileAttachmentViewModel> UploadAttachment(string containerName, FileContent file, string? folderPath)
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            var uniqueId = Guid.NewGuid();
            var azureUri = await UploadFileContent(containerClient, uniqueId, file, folderPath);

            var fileAttachment = new UnifiedPlatform.Models.dboSchema.FileAttachment
            {
                UniqueId = uniqueId,
                FileName = file.FileName,
                ContentType = file.ContentType,
                AzureUri = azureUri
            };
            _unifiedPlatformDataContext.FileAttachments.Add(fileAttachment);

            await _unifiedPlatformDataContext.SaveChangesAsync();

            return ToViewModel(fileAttachment);
        }



        public async Task<FileAttachmentViewModel?> UpdateAttachment(string containerName, int id, FileContent file, string? folderPath)
        {
            var attachmentToUpdate = await _unifiedPlatformDataContext.FileAttachments.FindAsync(id);

            if (attachmentToUpdate == null)
                return await UploadAttachment(containerName, file, folderPath);

            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            var azureUri = await UploadFileContent(containerClient, attachmentToUpdate.UniqueId, file, folderPath);

            attachmentToUpdate.FileName = file.FileName;
            attachmentToUpdate.ContentType = file.ContentType;
            attachmentToUpdate.AzureUri = azureUri;

            await _unifiedPlatformDataContext.SaveChangesAsync();

            return ToViewModel(attachmentToUpdate);
        }

        public async Task<bool> DeleteAttachment(string containerName, int id)
        {
            var attachmentToDelete = await _unifiedPlatformDataContext.FileAttachments.FindAsync(id);

            if (attachmentToDelete == null)
                return false;

            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(attachmentToDelete.UniqueId.ToString());
            await blobClient.DeleteIfExistsAsync();
            _unifiedPlatformDataContext.FileAttachments.Remove(attachmentToDelete);
            await _unifiedPlatformDataContext.SaveChangesAsync();
            return true;
        }

        public async Task<Message> AttachFilesToEmailAsync(string containerName, Message message, List<FileAttachmentViewModel> attachments)
        {
            if (message.Attachments == null)
            {
                message.Attachments = new List<Attachment>();
            }

            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);

            foreach (var attachment in attachments)
            {
                try
                {
                    var blobClient = containerClient.GetBlobClient(attachment.UniqueId.ToString());

                    using (var memoryStream = new MemoryStream())
                    {
                        await blobClient.DownloadToAsync(memoryStream);
                        memoryStream.Position = 0;

                        var graphAttachment = new FileAttachment
                        {
                            Name = attachment.FileName,
                            ContentType = attachment.ContentType,
                            ContentBytes = memoryStream.ToArray(),
                            IsInline = false
                        };

                        message.Attachments!.Add(graphAttachment);
                    }
                }
                catch (Exception ex)
                {
                    await _loggingService.Log(new ClientLogViewModel
                    {
                        Level = "Error",
                        Message = $"Error attaching file {attachment.FileName}",
                        Data = ex.Message,
                        Username = "FileService",
                        Source = nameof(AttachFilesToEmailAsync)
                    });
                }
            }

            return message;
        }

        /// <summary>
        /// Uploads file content to Azure Blob Storage and returns the Azure URI
        /// </summary>
        /// <param name="containerClient">The blob container client</param>
        /// <param name="fileUniqueId">The unique ID of the file</param>
        /// <param name="fileContent">The content of the file</param>
        /// <param name="folderPath">The folder path within the container</param>
        /// <returns>The Azure URI of the uploaded file</returns>
        private async Task<string> UploadFileContent(BlobContainerClient containerClient, Guid fileUniqueId, FileContent fileContent, string? folderPath)
        {
            containerClient.CreateIfNotExists();

            var blobClient = containerClient.GetBlobClient(Path.Combine(folderPath ?? "", fileUniqueId.ToString()));
            await blobClient.DeleteIfExistsAsync();

            using (var stream = new MemoryStream(fileContent.Bytes.ToArray()))
            {
                var uploadResponse = await blobClient.UploadAsync(stream, new BlobHttpHeaders { ContentType = fileContent.ContentType });
                return blobClient.Uri.AbsoluteUri;
            }
        }


        /// <summary>
        /// Converts a FileAttachment entity to a FileAttachmentViewModel
        /// </summary>
        /// <param name="fileAttachment">The FileAttachment entity</param>
        /// <returns>The corresponding FileAttachmentViewModel</returns>
        private FileAttachmentViewModel ToViewModel(UnifiedPlatform.Models.dboSchema.FileAttachment fileAttachment)
        {
            return new FileAttachmentViewModel
            {
                Id = fileAttachment.Id,
                UniqueId = fileAttachment.UniqueId,
                FileName = fileAttachment.FileName,
                ContentType = fileAttachment.ContentType,
                AzureUri = fileAttachment.AzureUri
            };
        }
    }
}

