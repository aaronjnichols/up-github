using SlugifyTask;

AssertEqual("project-phoenix", SlugGenerator.CreateSlug("  Project Phoenix!  ", Array.Empty<string>()), "simple slug");
AssertEqual("r-d-civil", SlugGenerator.CreateSlug("R&D / Civil", Array.Empty<string>()), "collapsed separators");
AssertEqual(
    "project-phoenix-3",
    SlugGenerator.CreateSlug("Project Phoenix", new[] { "project-phoenix", "project-phoenix-2" }),
    "next suffix");

Console.WriteLine("slugify validator passed");

static void AssertEqual(string expected, string actual, string name)
{
    if (!string.Equals(expected, actual, StringComparison.Ordinal))
    {
        throw new InvalidOperationException($"{name}: expected '{expected}' but found '{actual}'.");
    }
}
