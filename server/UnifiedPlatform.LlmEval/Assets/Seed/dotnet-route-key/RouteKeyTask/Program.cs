using RouteKeyTask;

AssertEqual(
    "project-locator:folders-by-projectid:get",
    RouteKeyBuilder.Build("/project-locator/", "/folders/{projectId}", "GET"),
    "parameterized route");
AssertEqual("pto:index:post", RouteKeyBuilder.Build("/pto", "/", "POST"), "index route");
AssertEqual(
    "document-processor:jobs-by-jobid-chunks:delete",
    RouteKeyBuilder.Build("//document-processor//", "//jobs//{jobId}//chunks//", "DELETE"),
    "duplicate separators");

Console.WriteLine("route key validator passed");

static void AssertEqual(string expected, string actual, string name)
{
    if (!string.Equals(expected, actual, StringComparison.Ordinal))
    {
        throw new InvalidOperationException($"{name}: expected '{expected}' but found '{actual}'.");
    }
}
