using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using UnifiedPlatform.WebApi.Files.ViewModels;
using UnifiedPlatform.WebApi.Logging.Services;
using UnifiedPlatform.WebApi.Services;

namespace UnifiedPlatform.WebApi.Files.Services
{
    public class FileService : IFileService
    {
        private readonly string unifiedPlatformConnectionString;
        private readonly BlobServiceClient _blobServiceClient;
        private const string ptoContainer = "portal-pto";
        private readonly ILoggingService _loggingService;

        public FileService(IConnectionStringsService connectionStringsService, BlobServiceClient blobServiceClient, ILoggingService loggingService)
        {
            unifiedPlatformConnectionString = connectionStringsService.UnifiedPlatformConnectionString;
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
            await using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                return await connection.QueryFirstOrDefaultAsync<FileAttachmentViewModel>(
                    """
                    SELECT * FROM FileAttachments
                    WHERE Id = @AttachmentId
                    """,
                    new { AttachmentId = id });
            }
        }

        public async Task<FileContentResult> DownloadAttachment(int id)
        {
            await using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                var attachment = await GetAttachment(id);
                if (attachment == null) { return new FileContentResult(new byte[0], "application/pdf"); }

                var blobClient = _blobServiceClient.GetBlobContainerClient(ptoContainer).GetBlobClient(attachment.FileName);
                var content = await blobClient.DownloadContentAsync();

                return new FileContentResult(content.Value.Content.ToArray(), attachment.ContentType)
                {
                    FileDownloadName = attachment.FileName
                };
            }
        }

        public async Task<FileAttachmentViewModel> UploadAttachment(IFormFile file)
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(ptoContainer);
            containerClient.CreateIfNotExists();

            await using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                var uniqueId = Guid.NewGuid();
                var blobClient = containerClient.GetBlobClient(uniqueId.ToString());
                await blobClient.UploadAsync(file.OpenReadStream(), new BlobHttpHeaders { ContentType = file.ContentType });

                var attachment = new FileAttachmentViewModel
                {
                    UniqueId = uniqueId,
                    FileName = file.FileName,
                    ContentType = file.ContentType,
                    AzureUri = blobClient.Uri.AbsoluteUri
                };

                var id = await connection.ExecuteScalarAsync<int>(
                    """
                    INSERT INTO FileAttachments (UniqueId, FileName, ContentType, AzureUri)
                    VALUES (@UniqueId, @FileName, @ContentType, @AzureUri);
                    SELECT CAST(SCOPE_IDENTITY() as int)
                    """,
                    new
                    {
                        UniqueId = attachment.UniqueId,
                        FileName = file.FileName,
                        ContentType = file.ContentType,
                        AzureUri = blobClient.Uri.AbsoluteUri
                    });

                attachment.Id = id;
                return attachment;
            }
        }

        public async Task<FileAttachmentViewModel?> UpdateAttachment(int id, IFormFile file)
        {
            await using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                var oldAttachment = await GetAttachment(id);
                if (oldAttachment == null)
                {
                    var newAttachment = await UploadAttachment(file);
                    return newAttachment;
                }
                else
                {
                    var containerClient = _blobServiceClient.GetBlobContainerClient(ptoContainer);
                    var oldBlobClient = containerClient.GetBlobClient(oldAttachment.UniqueId.ToString());
                    await oldBlobClient.DeleteIfExistsAsync();

                    var newBlobClient = containerClient.GetBlobClient(oldAttachment.UniqueId.ToString());

                    await newBlobClient.UploadAsync(
                        file.OpenReadStream(),
                        new BlobHttpHeaders { ContentType = file.ContentType },
                        cancellationToken: CancellationToken.None
                        );

                    var updatedAttachment = new FileAttachmentViewModel
                    {
                        Id = id,
                        UniqueId = oldAttachment.UniqueId,
                        FileName = file.FileName,
                        ContentType = file.ContentType,
                        AzureUri = newBlobClient.Uri.AbsoluteUri
                    };

                    await connection.ExecuteAsync(
                        """
                        UPDATE FileAttachments SET
                        FileName = @FileName,
                        ContentType = @ContentType,
                        AzureUri = @AzureUri
                        WHERE Id = @Id
                        """, updatedAttachment);

                    return updatedAttachment;
                }
            }
        }

        public async Task<bool> DeleteAttachment(int id)
        {
            await using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                var attachment = await GetAttachment(id);
                if (attachment != null)
                {
                    var containerClient = _blobServiceClient.GetBlobContainerClient(ptoContainer);
                    var blobClient = containerClient.GetBlobClient(attachment.FileName);

                    try
                    {
                        await blobClient.DeleteIfExistsAsync();
                        await connection.ExecuteAsync("DELETE FROM FileAttachments WHERE Id = @AttachmentId", new { AttachmentId = id });
                        return true;
                    }
                    catch (Exception ex)
                    {
                        var httpcontext = new DefaultHttpContext();
                        await _loggingService.Log(
                            new Logging.ViewModels.ClientLogViewModel()
                            {
                                Level = "Error",
                                Message = ex.Message,
                                Data = ex,
                                Source = ex.Source ?? httpcontext.Request.Path,
                                Username = httpcontext.User.Identity!.Name!.Replace("AHI\\", "")
                            });
                        return false;
                    }
                }

                return false;
            }
        }
    }
}
