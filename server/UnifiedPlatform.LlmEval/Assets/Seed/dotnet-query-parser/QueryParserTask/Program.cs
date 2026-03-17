using QueryParserTask;

var defaults = TaskQueryParser.Parse(new Dictionary<string, string?>());
AssertEqual(1, defaults.Page, "default page");
AssertEqual(25, defaults.PageSize, "default page size");
AssertEqual(false, defaults.IncludeClosed, "default includeClosed");
AssertEqual<string?>(null, defaults.Search, "default search");

var clamped = TaskQueryParser.Parse(new Dictionary<string, string?>
{
    ["page"] = "-4",
    ["pageSize"] = "999"
});
AssertEqual(1, clamped.Page, "clamped page");
AssertEqual(100, clamped.PageSize, "clamped page size");

var parsed = TaskQueryParser.Parse(new Dictionary<string, string?>
{
    ["includeClosed"] = "TRUE",
    ["search"] = " bridges "
});
AssertEqual(true, parsed.IncludeClosed, "includeClosed parsing");
AssertEqual("bridges", parsed.Search, "trimmed search");

Console.WriteLine("query parser validator passed");

static void AssertEqual<T>(T expected, T actual, string name)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
    {
        throw new InvalidOperationException($"{name}: expected '{expected}' but found '{actual}'.");
    }
}
