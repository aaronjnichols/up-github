using System.ClientModel;

namespace UnifiedPlatform.Common.Services.TitleResearch;

public static class TitleResearchFailureClassifier
{
    private const string StructuredPrefix = "TITLE_RESEARCH_FAILURE";

    public static TitleResearchFailureInfo Classify(Exception exception, int attempts = 1, string? batchRange = null, bool usedCompaction = false)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var code = exception switch
        {
            TaskCanceledException => TitleResearchFailureCodes.TransientModelError,
            HttpRequestException => TitleResearchFailureCodes.TransientModelError,
            TimeoutException => TitleResearchFailureCodes.TransientModelError,
            ClientResultException clientResultException when IsTransientStatus(clientResultException.Status) =>
                TitleResearchFailureCodes.TransientModelError,
            ClientResultException clientResultException when IsOversizedPayload(clientResultException.Status, clientResultException.Message) =>
                TitleResearchFailureCodes.OversizedImage,
            _ when IsOversizedPayload(null, exception.Message) => TitleResearchFailureCodes.OversizedImage,
            _ => TitleResearchFailureCodes.ProcessingError
        };

        return Create(code, attempts, batchRange, usedCompaction);
    }

    public static TitleResearchFailureInfo Create(string code, int attempts = 1, string? batchRange = null, bool usedCompaction = false)
    {
        return new(code, GetSummary(code), attempts, batchRange, usedCompaction);
    }

    public static TitleResearchFailureInfo? ParseStructuredLog(string? log)
    {
        if (string.IsNullOrWhiteSpace(log))
        {
            return null;
        }

        var firstLine = log
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault();

        if (string.IsNullOrWhiteSpace(firstLine) || !firstLine.StartsWith(StructuredPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var parts = firstLine.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var values = parts
            .Skip(1)
            .Select(part => part.Split('=', 2, StringSplitOptions.TrimEntries))
            .Where(part => part.Length == 2)
            .ToDictionary(part => part[0], part => part[1], StringComparer.OrdinalIgnoreCase);

        if (!values.TryGetValue("code", out var code) || string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var attempts = values.TryGetValue("attempts", out var attemptsValue) && int.TryParse(attemptsValue, out var parsedAttempts)
            ? parsedAttempts
            : 1;
        var batchRange = values.TryGetValue("batch", out var batchValue) ? batchValue : null;
        var usedCompaction = values.TryGetValue("compacted", out var compactedValue) && bool.TryParse(compactedValue, out var parsedCompacted)
            ? parsedCompacted
            : false;

        return Create(code, attempts, batchRange, usedCompaction);
    }

    public static TitleResearchFailureInfo ClassifyLog(string? log)
    {
        if (TryGetFailureInfo(log, out var failureInfo))
        {
            return failureInfo;
        }

        return Create(TitleResearchFailureCodes.ProcessingError);
    }

    public static bool TryGetFailureInfo(string? log, out TitleResearchFailureInfo failureInfo)
    {
        var structured = ParseStructuredLog(log);
        if (structured is not null)
        {
            failureInfo = structured;
            return true;
        }

        if (string.IsNullOrWhiteSpace(log))
        {
            failureInfo = Create(TitleResearchFailureCodes.ProcessingError);
            return false;
        }

        var code = IsOversizedPayload(null, log)
            ? TitleResearchFailureCodes.OversizedImage
            : IsTransientMessage(log)
                ? TitleResearchFailureCodes.TransientModelError
                : IsEmptyResponseMessage(log)
                    ? TitleResearchFailureCodes.EmptyModelResponse
                    : IsFileConversionMessage(log)
                        ? TitleResearchFailureCodes.FileConversionError
                        : TitleResearchFailureCodes.ProcessingError;

        failureInfo = Create(code);
        return true;
    }

    public static string FormatStructuredLog(TitleResearchFailureInfo failureInfo, string detail)
    {
        ArgumentNullException.ThrowIfNull(failureInfo);

        var header = string.Join(
            "|",
            StructuredPrefix,
            $"code={failureInfo.Code}",
            $"attempts={Math.Max(1, failureInfo.Attempts)}",
            $"batch={failureInfo.BatchRange ?? "all"}",
            $"compacted={failureInfo.UsedCompaction.ToString().ToLowerInvariant()}");

        return string.IsNullOrWhiteSpace(detail)
            ? header
            : $"{header}{Environment.NewLine}{detail}";
    }

    public static bool IsOversizedPayload(int? status, string? message)
    {
        if (status == 413)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            return false;
        }

        var lowered = message.ToLowerInvariant();
        return lowered.Contains("too large", StringComparison.Ordinal)
            || lowered.Contains("too big", StringComparison.Ordinal)
            || lowered.Contains("payload too large", StringComparison.Ordinal)
            || lowered.Contains("request entity too large", StringComparison.Ordinal)
            || lowered.Contains("maximum limit", StringComparison.Ordinal)
            || lowered.Contains("exceeds limit", StringComparison.Ordinal)
            || lowered.Contains("image size", StringComparison.Ordinal)
            || lowered.Contains("max image", StringComparison.Ordinal);
    }

    public static bool IsTransientStatus(int status)
        => status == 408 || status == 429 || status >= 500;

    private static bool IsTransientMessage(string message)
    {
        var lowered = message.ToLowerInvariant();
        return lowered.Contains("network error", StringComparison.Ordinal)
            || lowered.Contains("timed out", StringComparison.Ordinal)
            || lowered.Contains("timeout", StringComparison.Ordinal)
            || lowered.Contains("temporarily unavailable", StringComparison.Ordinal)
            || lowered.Contains("status 408", StringComparison.Ordinal)
            || lowered.Contains("status 429", StringComparison.Ordinal)
            || lowered.Contains("status 5", StringComparison.Ordinal);
    }

    private static bool IsEmptyResponseMessage(string message)
    {
        var lowered = message.ToLowerInvariant();
        return lowered.Contains("empty response", StringComparison.Ordinal)
            || lowered.Contains("returned an empty response", StringComparison.Ordinal)
            || lowered.Contains("returned no usable result", StringComparison.Ordinal)
            || lowered.Contains("no response from api request", StringComparison.Ordinal)
            || lowered.Contains("no content found in the response", StringComparison.Ordinal);
    }

    private static bool IsFileConversionMessage(string message)
    {
        var lowered = message.ToLowerInvariant();
        return lowered.Contains("could not be converted", StringComparison.Ordinal)
            || lowered.Contains("no image content was generated", StringComparison.Ordinal)
            || lowered.Contains("unsupported image format", StringComparison.Ordinal)
            || lowered.Contains("unable to identify image", StringComparison.Ordinal)
            || lowered.Contains("unable to decode image", StringComparison.Ordinal);
    }

    private static string GetSummary(string code)
    {
        return code switch
        {
            TitleResearchFailureCodes.OversizedImage => "This document image was too large to process automatically.",
            TitleResearchFailureCodes.TransientModelError => "The extraction service was temporarily unavailable while processing this file.",
            TitleResearchFailureCodes.EmptyModelResponse => "The extraction service returned no usable result for this file.",
            TitleResearchFailureCodes.FileConversionError => "This file could not be converted into a reviewable image payload.",
            _ => "This file could not be processed automatically."
        };
    }
}
