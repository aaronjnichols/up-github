
namespace UnifiedPlatform.WebApi.Files.ViewModels
{
    public class FileAttachmentViewModel
    {
        public int Id { get; set; }
        public required Guid UniqueId { get; set; }
        public required string FileName { get; set; }
        public required string ContentType { get; set; }
        public string? AzureUri { get; set; }
    }
}
