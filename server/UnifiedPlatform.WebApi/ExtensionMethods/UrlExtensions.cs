namespace UnifiedPlatform.WebApi.ExtensionMethods
{
    public static class UrlExtensions
    {
        /// <summary>
        /// Combines multiple URL segments into a single URL path.
        /// </summary>
        /// <param name="segments">The URL segments to combine.</param>
        /// <returns>The combined URL path.</returns>
        public static string CombineUrlPath(params string[] segments)
        {
            // 1. Trim leading and trailing slashes from each segment.
            // 2. Aggregate them back together, inserting a single '/' in between.
            return "/" + string.Join("/", segments.Select(s => s.Trim('/')));
        }
    }
}
