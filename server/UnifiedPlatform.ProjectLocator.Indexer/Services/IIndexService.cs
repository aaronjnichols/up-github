using Result = UnifiedPlatform.Common.Results.Result;

namespace UnifiedPlatform.ProjectLocator.Indexer.Services
{
    internal interface IIndexService
    {
        Result Index(IndexServiceOptions options);
    }
}
