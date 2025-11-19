namespace UnifiedPlatform.ProjectLocator.Common.ViewModels
{
    public class IndexedFile
    {
        public required string Id { get; set; }
        public required string ParentFolderId { get; set; }
        public required string Server { get; set; }
        public required string Name { get; set; }
        public required string Extension { get; set; }
        public required string Path { get; set; }
        public required long FileSize { get; set; }
        public required long CreationTimeUtc { get; set; }
        public required long LastAccessTimeUtc { get; set; }
        public required long LastWriteTimeUtc { get; set; }
        public required long IndexedTimeUtc { get; set; }
    }
}
