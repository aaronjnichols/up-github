namespace PagingCursorTestTask;

public static class CursorPager
{
    public static string Encode(int offset, int pageSize)
    {
        if (offset == 0)
        {
            return "start";
        }

        var payload = $"{offset}:{pageSize}";
        return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(payload));
    }

    public static (int Offset, int PageSize) Decode(string cursor)
    {
        if (string.Equals(cursor, "start", StringComparison.OrdinalIgnoreCase))
        {
            return (0, 25);
        }

        var decoded = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(cursor));
        var parts = decoded.Split(':', StringSplitOptions.RemoveEmptyEntries);
        return (int.Parse(parts[0]), int.Parse(parts[1]));
    }
}
