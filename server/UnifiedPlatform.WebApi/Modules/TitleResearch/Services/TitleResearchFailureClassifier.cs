namespace UnifiedPlatform.WebApi.Modules.TitleResearch.Services;

internal static class TitleResearchFailureClassifier
{
    public static TitleResearchFailureDetails Classify(string? log)
    {
        var failure = UnifiedPlatform.Common.Services.TitleResearch.TitleResearchFailureClassifier.ClassifyLog(log);
        return new TitleResearchFailureDetails(failure.Code, failure.Summary);
    }
}

internal sealed record TitleResearchFailureDetails(string FailureCode, string FailureSummary);
