namespace UnifiedPlatform.ProjectLocator.Common.ViewModels
{
    public class IndexedSearchResult
    {
        public required string Id { get; set; }
        public required string Path { get; set; }
        public string? Extension { get; set; }
    }
}
