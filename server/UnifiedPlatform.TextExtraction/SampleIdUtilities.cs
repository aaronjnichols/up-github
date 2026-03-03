using System.Globalization;
using System.Text.RegularExpressions;

internal static class SampleIdUtilities
{
    private static readonly HashSet<string> EmptyTokens = new(StringComparer.OrdinalIgnoreCase)
    {
        "",
        "n/a",
        "na",
        "null",
        "none"
    };

    public static string? NormalizeId(string? value)
    {
        var text = NormalizeText(value);
        if (text is null)
        {
            return null;
        }

        var compact = Regex.Replace(text, @"[,\s]", "");
        if (string.IsNullOrWhiteSpace(compact))
        {
            return null;
        }

        if (Regex.IsMatch(compact, @"^\d+(?:\.0+)?$") &&
            decimal.TryParse(compact, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            return decimal.Truncate(number).ToString(CultureInfo.InvariantCulture);
        }

        return compact.ToUpperInvariant();
    }

    public static bool TryGetNumericReception(string? sampleId, out string reception)
    {
        var normalized = NormalizeId(sampleId);
        if (!string.IsNullOrWhiteSpace(normalized) && IsDigitsOnly(normalized))
        {
            reception = normalized;
            return true;
        }

        reception = string.Empty;
        return false;
    }

    public static bool IsDigitsOnly(string value) => value.All(char.IsDigit);

    public static string ToSafeFileName(string value) =>
        Regex.Replace(value, @"[^A-Za-z0-9_.-]+", "_");

    private static string? NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = Regex.Replace(value.Trim(), @"\s+", " ").Trim(' ', '\t', '\r', '\n', '"', '\'');
        return EmptyTokens.Contains(text) ? null : text;
    }
}
