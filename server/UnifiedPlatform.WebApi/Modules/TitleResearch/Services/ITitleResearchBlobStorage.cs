namespace UnifiedPlatform.WebApi.Modules.TitleResearch.Services;

public interface ITitleResearchBlobStorage
{
    Task UploadAsync(string containerName, string blobPath, IFormFile file, CancellationToken cancellationToken = default);
    Task<string> UploadAsync(string containerName, string blobPath, Stream content, string contentType, CancellationToken cancellationToken = default);
    Task<Stream?> OpenReadAsync(string containerName, string blobPath, CancellationToken cancellationToken = default);
    Task DeleteIfExistsAsync(string containerName, string blobPath, CancellationToken cancellationToken = default);
}
