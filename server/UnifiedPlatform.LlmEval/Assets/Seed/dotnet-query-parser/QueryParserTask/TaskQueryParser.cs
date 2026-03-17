using System.Collections.Generic;

namespace QueryParserTask;

public sealed record TaskQuery(int Page, int PageSize, bool IncludeClosed, string? Search);

public static class TaskQueryParser
{
    public static TaskQuery Parse(IReadOnlyDictionary<string, string?> query)
    {
        var page = query.TryGetValue("page", out var rawPage) && int.TryParse(rawPage, out var parsedPage)
            ? parsedPage
            : 0;
        var pageSize = query.TryGetValue("pageSize", out var rawPageSize) && int.TryParse(rawPageSize, out var parsedPageSize)
            ? parsedPageSize
            : 0;
        var includeClosed = query.TryGetValue("includeClosed", out var rawIncludeClosed) && rawIncludeClosed == "true";
        var search = query.TryGetValue("search", out var rawSearch) ? rawSearch : string.Empty;

        return new TaskQuery(page, pageSize, includeClosed, search);
    }
}
