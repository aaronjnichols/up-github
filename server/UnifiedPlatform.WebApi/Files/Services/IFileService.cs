using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.WebApi.Files.ViewModels;

namespace UnifiedPlatform.WebApi.Files.Services
{
    public interface IFileService
    {
        Task<FileAttachmentViewModel?> GetAttachment(int id);
        Task<FileContentResult> DownloadAttachment(int id);
        Task<FileAttachmentViewModel> UploadAttachment(IFormFile file);
        Task<FileAttachmentViewModel?> UpdateAttachment(int id, IFormFile file);
        Task<bool> DeleteAttachment(int id);
    }
}
