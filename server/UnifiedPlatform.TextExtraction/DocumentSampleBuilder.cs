using System.Text.RegularExpressions;

public static class DocumentSampleBuilder
{
    private static readonly Regex PagePattern = new(@"(.+?)_page\d+\.[^.]+$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static List<DocumentSample> BuildSamples(IReadOnlyList<string> imagePaths)
    {
        var grouped = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var imagePath in imagePaths)
        {
            var fileName = Path.GetFileName(imagePath);
            var match = PagePattern.Match(fileName);
            var stem = match.Success
                ? match.Groups[1].Value
                : Path.GetFileNameWithoutExtension(fileName);
            var sampleId = SampleIdUtilities.NormalizeId(stem) ?? stem;

            if (!grouped.TryGetValue(sampleId, out var paths))
            {
                paths = [];
                grouped[sampleId] = paths;
            }

            paths.Add(imagePath);
        }

        return grouped
            .Select(item => new DocumentSample(item.Key, item.Value.OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToList()))
            .OrderBy(sample => SampleIdUtilities.IsDigitsOnly(sample.SampleId) ? 0 : 1)
            .ThenBy(
                sample => GetSampleSortValue(sample.SampleId),
                StringComparer.OrdinalIgnoreCase)
            .ToList();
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
