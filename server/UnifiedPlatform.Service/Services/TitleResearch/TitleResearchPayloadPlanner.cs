using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Processing;

namespace UnifiedPlatform.Service.Services.TitleResearch;

public sealed record TitleResearchPayloadOptions(
    int MaxPagesPerCall,
    int BatchOverlapPages,
    int MaxPayloadBytesPerCall,
    int ImageMaxBytes,
    int ImageMaxLongSidePixels,
    int ImageJpegQuality);

public sealed record TitleResearchPreparedPage(
    int PageNumber,
    byte[] Data,
    string MediaType,
    int ByteCount,
    int LongSidePixels,
    bool UsedCompaction);

public sealed record TitleResearchPreparedFile(
    IReadOnlyList<TitleResearchPreparedPage> Pages);

public sealed record TitleResearchBatch(
    int StartPage,
    int EndPage,
    IReadOnlyList<TitleResearchPreparedPage> Pages,
    int PayloadBytes)
{
    public string Range => $"{StartPage}-{EndPage}";
}

public static class TitleResearchPayloadPlanner
{
    public static TitleResearchPreparedPage PreparePage(
        byte[] data,
        string mediaType,
        int pageNumber,
        TitleResearchPayloadOptions options)
    {
        var longSidePixels = GetLongSidePixels(data);
        var needsCompaction = data.Length > options.ImageMaxBytes || longSidePixels > options.ImageMaxLongSidePixels;
        if (!needsCompaction)
        {
            return new(pageNumber, data, mediaType, data.Length, longSidePixels, false);
        }

        var compacted = CompactToJpeg(data, options.ImageMaxLongSidePixels, options.ImageJpegQuality);
        return new(pageNumber, compacted, "image/jpeg", compacted.Length, GetLongSidePixels(compacted), true);
    }

    public static TitleResearchPreparedPage CompactPageAggressively(
        TitleResearchPreparedPage page,
        TitleResearchPayloadOptions options)
    {
        var compacted = CompactToJpeg(page.Data, Math.Min(options.ImageMaxLongSidePixels, 1600), Math.Min(options.ImageJpegQuality, 65));
        return new(page.PageNumber, compacted, "image/jpeg", compacted.Length, GetLongSidePixels(compacted), true);
    }

    public static TitleResearchPreparedFile PrepareFile(IReadOnlyList<TitleResearchPreparedPage> pages)
        => new(pages);

    public static IReadOnlyList<TitleResearchBatch> PlanBatches(
        IReadOnlyList<TitleResearchPreparedPage> pages,
        TitleResearchPayloadOptions options)
    {
        if (pages.Count == 0)
        {
            return [];
        }

        var maxPagesPerCall = Math.Max(1, options.MaxPagesPerCall);
        var maxPayloadBytesPerCall = Math.Max(1, options.MaxPayloadBytesPerCall);
        var overlap = Math.Clamp(options.BatchOverlapPages, 0, maxPagesPerCall - 1);
        var batches = new List<TitleResearchBatch>();
        var startIndex = 0;

        while (startIndex < pages.Count)
        {
            var endIndexExclusive = startIndex;
            var payloadBytes = 0;

            while (endIndexExclusive < pages.Count)
            {
                if (endIndexExclusive > startIndex && endIndexExclusive - startIndex >= maxPagesPerCall)
                {
                    break;
                }

                var nextPage = pages[endIndexExclusive];
                if (endIndexExclusive > startIndex && payloadBytes + nextPage.ByteCount > maxPayloadBytesPerCall)
                {
                    break;
                }

                payloadBytes += nextPage.ByteCount;
                endIndexExclusive++;
            }

            if (endIndexExclusive == startIndex)
            {
                payloadBytes = pages[endIndexExclusive].ByteCount;
                endIndexExclusive++;
            }

            var batchPages = pages
                .Skip(startIndex)
                .Take(endIndexExclusive - startIndex)
                .ToList();
            batches.Add(new(batchPages.First().PageNumber, batchPages.Last().PageNumber, batchPages, payloadBytes));

            if (endIndexExclusive >= pages.Count)
            {
                break;
            }

            startIndex = Math.Max(endIndexExclusive - overlap, startIndex + 1);
        }

        return batches;
    }

    private static int GetLongSidePixels(byte[] data)
    {
        var imageInfo = Image.Identify(data) ?? throw new InvalidOperationException("Unable to identify image dimensions.");
        return Math.Max(imageInfo.Width, imageInfo.Height);
    }

    private static byte[] CompactToJpeg(byte[] data, int maxLongSidePixels, int quality)
    {
        using var image = Image.Load(data);
        var longSide = Math.Max(image.Width, image.Height);
        if (longSide > maxLongSidePixels)
        {
            var ratio = (double)maxLongSidePixels / longSide;
            var targetWidth = Math.Max(1, (int)Math.Round(image.Width * ratio));
            var targetHeight = Math.Max(1, (int)Math.Round(image.Height * ratio));
            image.Mutate(context => context.Resize(targetWidth, targetHeight));
        }

        using var output = new MemoryStream();
        image.SaveAsJpeg(output, new JpegEncoder { Quality = quality });
        return output.ToArray();
    }
}
