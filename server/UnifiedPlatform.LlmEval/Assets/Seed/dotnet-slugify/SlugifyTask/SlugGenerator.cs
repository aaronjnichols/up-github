using System.Collections.Generic;
using System.Text;

namespace SlugifyTask;

public static class SlugGenerator
{
    public static string CreateSlug(string value, IReadOnlyCollection<string> existingSlugs)
    {
        var builder = new StringBuilder();

        foreach (var character in value.Trim().ToLowerInvariant())
        {
            builder.Append(char.IsLetterOrDigit(character) ? character : '-');
        }

        var slug = builder.ToString();
        if (!existingSlugs.Contains(slug))
        {
            return slug;
        }

        return $"{slug}-1";
    }
}
