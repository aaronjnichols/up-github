using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DocumentProcessingSchema;
using UnifiedPlatform.WebApi.Modules.DocumentProcessor.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DocumentProcessor.Services
{
    /// <summary>
    /// Service for managing document groups and their associated documents.
    /// </summary>
    public interface IDocumentGroupService
    {
        /// <summary>
        /// Retrieves all non-deleted document groups.
        /// </summary>
        /// <returns>A list of document group responses.</returns>
        Task<List<DocumentGroupResponse>> GetDocumentGroups();

        /// <summary>
        /// Retrieves document groups that the current user has access to.
        /// </summary>
        /// <returns>A list of accessible document group responses.</returns>
        Task<List<DocumentGroupResponse>> GetAccessibleDocumentGroups();

        /// <summary>
        /// Retrieves a specific document group by its unique code.
        /// </summary>
        /// <param name="code">The unique code of the document group.</param>
        /// <returns>The document group response if found; otherwise, null.</returns>
        Task<DocumentGroupResponse?> GetDocumentGroup(Guid code);

        /// <summary>
        /// Retrieves documents associated with a specific document group code.
        /// </summary>
        /// <param name="code">The unique code of the document group.</param>
        /// <returns>A list of document responses.</returns>
        Task<List<DocumentResponse>> GetDocuments(Guid code);

        /// <summary>
        /// Creates a new document group.
        /// </summary>
        /// <param name="request">The request data for creating the document group.</param>
        /// <returns>The created document group response.</returns>
        Task<DocumentGroupResponse> CreateDocumentGroup(CreateDocumentGroupRequest request);

        /// <summary>
        /// Updates an existing document group.
        /// </summary>
        /// <param name="code">The unique code of the document group to update.</param>
        /// <param name="request">The updated document group data.</param>
        /// <returns>The updated document group response if successful; otherwise, null.</returns>
        Task<DocumentGroupResponse?> UpdateDocumentGroup(Guid code, UpdateDocumentGroupRequest request);

        /// <summary>
        /// Deletes a document group and its associated queue messages.
        /// </summary>
        /// <param name="code">The unique code of the document group to delete.</param>
        /// <returns>True if the deletion was successful; otherwise, false.</returns>
        Task<bool> DeleteDocumentGroup(Guid code);

        /// <summary>
        /// Deletes a specific document from a document group, including its blobs and associated chunks.
        /// </summary>
        /// <param name="code">The unique code of the document group.</param>
        /// <param name="documentId">The identifier of the document to delete.</param>
        /// <returns>True if the deletion was successful; otherwise, false.</returns>
        Task<bool> DeleteDocument(Guid code, int documentId);

        /// <summary>
        /// Uploads files to a specific document group and creates document records.
        /// </summary>
        /// <param name="code">The unique code of the document group.</param>
        /// <param name="files">The collection of files to upload.</param>
        /// <returns>True if the upload was successful; otherwise, false.</returns>
        Task<bool> UploadFiles(Guid code, IFormFileCollection files);

        /// <summary>
        /// Finalizes a document group by sending a message to the processing queue.
        /// </summary>
        /// <param name="code">The unique code of the document group to finalize.</param>
        /// <returns>True if successful; otherwise, false.</returns>
        Task<bool> FinalizeDocumentGroup(Guid code);
    }

    public class DocumentGroupService : IDocumentGroupService
    {
        private readonly UnifiedPlatformDataContext _context;
        private readonly BlobServiceClient _blobServiceClient;
        private readonly QueueServiceClient _queueServiceClient;
        private readonly IConfigurationService _configurationService;
        private readonly IDocumentGroupSecurityService _securityService;
        private readonly string _containerName;
        private readonly string _completeContainerName;
        private readonly string _queueName;
        private readonly string _embeddingQueueName;

        public DocumentGroupService(
            UnifiedPlatformDataContext context,
            BlobServiceClient blobServiceClient,
            QueueServiceClient queueServiceClient,
            IConfigurationService configurationService,
            IDocumentGroupSecurityService securityService
        )
        {
            _context = context;
            _blobServiceClient = blobServiceClient;
            _queueServiceClient = queueServiceClient;
            _configurationService = configurationService;
            _securityService = securityService;

            _containerName = _configurationService.DocumentProcessorConfig.ContainerName;
            _completeContainerName = _configurationService.DocumentProcessorConfig.CompleteContainerName;
            _queueName = _configurationService.DocumentProcessorConfig.QueueName;
            _embeddingQueueName = _configurationService.DocumentProcessorConfig.EmbeddingQueueName;
        }

        /// <inheritdoc />
        public async Task<List<DocumentGroupResponse>> GetDocumentGroups()
        {
            var query = _context.DocumentProcessingDocumentGroups
                .Where(dg => !dg.IsDeleted);

            return await query
                .OrderByDescending(dg => dg.CreatedUtc)
                .Select(dg => new DocumentGroupResponse
                {
                    Id = dg.Id,
                    Code = dg.Code,
                    Name = dg.Name,
                    Description = dg.Description,
                    SearchHint = dg.SearchHint,
                    IsActive = dg.IsActive,
                    CreatedUtc = dg.CreatedUtc
                })
                .ToListAsync();
        }

        /// <inheritdoc />
        public async Task<List<DocumentGroupResponse>> GetAccessibleDocumentGroups()
        {
            var accessibleIds = await _securityService.GetAccessibleDocumentGroupIdsAsync();

            var query = _context.DocumentProcessingDocumentGroups
                .Where(dg => !dg.IsDeleted && dg.IsActive && accessibleIds.Contains(dg.Id));

            return await query
                .OrderByDescending(dg => dg.CreatedUtc)
                .Select(dg => new DocumentGroupResponse
                {
                    Id = dg.Id,
                    Code = dg.Code,
                    Name = dg.Name,
                    Description = dg.Description,
                    SearchHint = dg.SearchHint,
                    IsActive = dg.IsActive,
                    CreatedUtc = dg.CreatedUtc
                })
                .ToListAsync();
        }

        /// <inheritdoc />
        public async Task<DocumentGroupResponse?> GetDocumentGroup(Guid code)
        {
            var dg = await _context.DocumentProcessingDocumentGroups
                .FirstOrDefaultAsync(dg => dg.Code == code && !dg.IsDeleted);

            if (dg == null) return null;

            return new DocumentGroupResponse
            {
                Id = dg.Id,
                Code = dg.Code,
                Name = dg.Name,
                Description = dg.Description,
                SearchHint = dg.SearchHint,
                IsActive = dg.IsActive,
                CreatedUtc = dg.CreatedUtc
            };
        }

        /// <inheritdoc />
        public async Task<List<DocumentResponse>> GetDocuments(Guid code)
        {
            return await _context.DocumentProcessingDocuments
                .Where(d => d.DocumentGroup.Code == code && !d.IsDeleted)
                .OrderBy(d => d.FileName)
                .Select(d => new DocumentResponse
                {
                    Id = d.Id,
                    FileName = d.FileName,
                    FileUrl = d.FileUrl,
                    FileType = d.FileType,
                    FileSize = d.FileSize,
                    ChunkingStartUtc = d.ChunkingStartUtc,
                    ChunkingEndUtc = d.ChunkingEndUtc,
                    EmbedStartUtc = d.EmbedStartUtc,
                    EmbedEndUtc = d.EmbedEndUtc,
                    CreatedUtc = d.CreatedUtc
                })
                .ToListAsync();
        }

        /// <inheritdoc />
        public async Task<DocumentGroupResponse> CreateDocumentGroup(CreateDocumentGroupRequest request)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var documentGroup = new DocumentProcessingDocumentGroup
            {
                Code = Guid.NewGuid(),
                Name = request.Name,
                Description = request.Description,
                SearchHint = request.SearchHint,
                IsActive = true
            };

            _context.DocumentProcessingDocumentGroups.Add(documentGroup);
            await _context.SaveChangesAsync();

            return new DocumentGroupResponse
            {
                Id = documentGroup.Id,
                Code = documentGroup.Code,
                Name = documentGroup.Name,
                Description = documentGroup.Description,
                SearchHint = documentGroup.SearchHint,
                IsActive = documentGroup.IsActive,
                CreatedUtc = documentGroup.CreatedUtc
            };
        }

        /// <inheritdoc />
        public async Task<DocumentGroupResponse?> UpdateDocumentGroup(Guid code, UpdateDocumentGroupRequest request)
        {
            var documentGroup = await _context.DocumentProcessingDocumentGroups
                .FirstOrDefaultAsync(dg => dg.Code == code && !dg.IsDeleted);

            if (documentGroup == null) return null;

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            documentGroup.Name = request.Name;
            documentGroup.Description = request.Description;
            documentGroup.SearchHint = request.SearchHint;
            documentGroup.IsActive = request.IsActive;

            await _context.SaveChangesAsync();

            return new DocumentGroupResponse
            {
                Id = documentGroup.Id,
                Code = documentGroup.Code,
                Name = documentGroup.Name,
                Description = documentGroup.Description,
                SearchHint = documentGroup.SearchHint,
                IsActive = documentGroup.IsActive,
                CreatedUtc = documentGroup.CreatedUtc
            };
        }

        /// <inheritdoc />
        public async Task<bool> DeleteDocumentGroup(Guid code)
        {
            var documentGroup = await _context.DocumentProcessingDocumentGroups
                .FirstOrDefaultAsync(dg => dg.Code == code && !dg.IsDeleted);

            if (documentGroup == null) return false;

            // Delete messages from queues
            await DeleteMessagesFromQueue(_queueName, code.ToString());
            await DeleteMessagesFromQueue(_embeddingQueueName, code.ToString());

            documentGroup.IsDeleted = true;

            await _context.SaveChangesAsync();

            return true;
        }

        /// <inheritdoc />
        public async Task<bool> DeleteDocument(Guid code, int documentId)
        {
            var document = await _context.DocumentProcessingDocuments
                .Include(d => d.DocumentGroup)
                .Include(d => d.DocumentProcessingDocumentChunks)
                .FirstOrDefaultAsync(d => d.Id == documentId && d.DocumentGroup.Code == code && !d.IsDeleted);

            if (document == null) return false;

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            // Soft delete the document
            document.IsDeleted = true;

            // Soft delete associated chunks
            foreach (var chunk in document.DocumentProcessingDocumentChunks)
            {
                chunk.IsDeleted = true;
            }

            // Delete original blob from upload container
            var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
            var blobPath = $"{code}/{document.FileName}";
            var blobClient = containerClient.GetBlobClient(blobPath);
            await blobClient.DeleteIfExistsAsync();

            // Delete all processed files from complete container (entire subfolder)
            var completeContainerClient = _blobServiceClient.GetBlobContainerClient(_completeContainerName);
            var fileNameWithoutExt = Path.GetFileNameWithoutExtension(document.FileName);
            var subfolderPrefix = $"{code}/{fileNameWithoutExt}/";

            await foreach (var blobItem in completeContainerClient.GetBlobsAsync(new GetBlobsOptions { Prefix = subfolderPrefix }))
            {
                var blobToDelete = completeContainerClient.GetBlobClient(blobItem.Name);
                await blobToDelete.DeleteIfExistsAsync();
            }

            await _context.SaveChangesAsync();

            return true;
        }

        private async Task DeleteMessagesFromQueue(string queueName, string messageContent)
        {
            var queueClient = _queueServiceClient.GetQueueClient(queueName);
            if (!await queueClient.ExistsAsync()) return;

            var allReceivedMessages = new List<QueueMessage>();

            try
            {
                // Try to find messages in the first 128 messages
                for (int i = 0; i < 4; i++)
                {
                    var response = await queueClient.ReceiveMessagesAsync(maxMessages: 32);
                    if (response.Value.Length == 0) break;

                    foreach (var message in response.Value)
                    {
                        if (message.MessageText == messageContent)
                        {
                            await queueClient.DeleteMessageAsync(message.MessageId, message.PopReceipt);
                        }
                        else
                        {
                            allReceivedMessages.Add(message);
                        }
                    }
                }
            }
            finally
            {
                // Put back the ones we didn't delete
                foreach (var message in allReceivedMessages)
                {
                    try
                    {
                        await queueClient.UpdateMessageAsync(message.MessageId, message.PopReceipt, visibilityTimeout: TimeSpan.Zero);
                    }
                    catch
                    {
                        // Ignore errors during cleanup
                    }
                }
            }
        }

        /// <inheritdoc />
        public async Task<bool> UploadFiles(Guid code, IFormFileCollection files)
        {
            var documentGroup = await _context.DocumentProcessingDocumentGroups
                .FirstOrDefaultAsync(dg => dg.Code == code && !dg.IsDeleted);

            if (documentGroup == null) return false;

            var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
            await containerClient.CreateIfNotExistsAsync();

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            foreach (var file in files)
            {
                var blobClient = containerClient.GetBlobClient($"{code}/{file.FileName}");
                using var stream = file.OpenReadStream();
                await blobClient.UploadAsync(stream, new BlobHttpHeaders { ContentType = file.ContentType });

                // Create document record if it doesn't exist
                var existingDoc = await _context.DocumentProcessingDocuments
                    .FirstOrDefaultAsync(d => d.DocumentGroupId == documentGroup.Id && d.FileName == file.FileName && !d.IsDeleted);

                if (existingDoc == null)
                {
                    var document = new DocumentProcessingDocument
                    {
                        DocumentGroupId = documentGroup.Id,
                        FileName = file.FileName,
                        FileUrl = blobClient.Uri.ToString(),
                        FileType = Path.GetExtension(file.FileName),
                        FileSize = file.Length,
                        IsDeleted = false
                    };
                    _context.DocumentProcessingDocuments.Add(document);
                }
                else
                {
                    existingDoc.FileUrl = blobClient.Uri.ToString();
                    existingDoc.FileSize = file.Length;
                }
            }

            await _context.SaveChangesAsync();

            return true;
        }

        /// <inheritdoc />
        public async Task<bool> FinalizeDocumentGroup(Guid code)
        {
            var documentGroup = await _context.DocumentProcessingDocumentGroups
                .FirstOrDefaultAsync(dg => dg.Code == code && !dg.IsDeleted);

            if (documentGroup == null) return false;

            var queueClient = _queueServiceClient.GetQueueClient(_queueName);
            await queueClient.CreateIfNotExistsAsync();
            await queueClient.SendMessageAsync(code.ToString());

            return true;
        }
    }
}
