using Microsoft.Graph.Models;
using UnifiedPlatform.Common.Models;

namespace UnifiedPlatform.Common.Services
{
    public interface IFileService
    {
        Task<FileAttachmentViewModel?> GetAttachment(int id);
        Task<FileContent?> DownloadAttachment(string containerName, int id);
        Task<FileAttachmentViewModel> UploadAttachment(string containerName, FileContent file, string? folderPath);
        Task<FileAttachmentViewModel?> UpdateAttachment(string containerName, int id, FileContent file, string? folderPath);
        Task<bool> DeleteAttachment(string containerName, int id);
        Task<Message> AttachFilesToEmailAsync(string containerName, Message message, List<FileAttachmentViewModel> attachments);
    }
}
