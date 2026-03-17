namespace RouteKeyTask;

public static class RouteKeyBuilder
{
    public static string Build(string moduleRoot, string path, string method)
    {
        var normalizedRoot = moduleRoot.Trim('/');
        var normalizedPath = path.Trim('/');
        return $"{normalizedRoot}:{normalizedPath}:{method.ToLowerInvariant()}";
    }
}
