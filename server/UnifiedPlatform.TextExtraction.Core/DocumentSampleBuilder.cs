using System.Text.RegularExpressions;

public static class DocumentSampleBuilder
{
    private static readonly Regex PagePattern = new(@"(.+?)_page\d+\.[^.]+$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static List<DocumentSample> BuildSamples(IReadOnlyList<string> imagePaths) =>
        imagePaths
            .Select(imagePath => new
            {
                ImagePath = imagePath,
                SampleId = GetSampleId(imagePath)
            })
            .GroupBy(item => item.SampleId, StringComparer.OrdinalIgnoreCase)
            .Select(group => new DocumentSample(
                group.Key,
                group
                    .Select(item => item.ImagePath)
                    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                    .ToList()))
            .OrderBy(sample => SampleIdUtilities.IsDigitsOnly(sample.SampleId) ? 0 : 1)
            .ThenBy(
                sample => GetSampleSortValue(sample.SampleId),
                StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static string GetSampleId(string imagePath)
    {
        var fileName = Path.GetFileName(imagePath);
        var match = PagePattern.Match(fileName);
        var stem = match.Success
            ? match.Groups[1].Value
            : Path.GetFileNameWithoutExtension(fileName);

        return SampleIdUtilities.NormalizeId(stem) ?? stem;
    }

    private static string GetSampleSortValue(string sampleId)
    {
        if (!SampleIdUtilities.IsDigitsOnly(sampleId))
        {
            return sampleId;
        }

        return long.TryParse(sampleId, out var numeric)
            ? numeric.ToString("D12")
            : sampleId.PadLeft(12, '0');
    }
}

public sealed record DocumentSample(string SampleId, IReadOnlyList<string> ImagePaths);
