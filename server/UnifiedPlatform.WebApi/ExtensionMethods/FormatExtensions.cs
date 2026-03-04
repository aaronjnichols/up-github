using TimeZoneConverter;

namespace UnifiedPlatform.WebApi.ExtensionMethods
{
    public static class FormatExtensions
    {
        public static string ToPeriodFormat(this DateTime dateTime)
        {
            return dateTime.ToString("yyyyMM");
        }

        public static DateTime StartOfWeek(this DateTime dt, DayOfWeek startOfWeek)
        {
            int diff = (7 + (dt.DayOfWeek - startOfWeek)) % 7;
            return dt.AddDays(-1 * diff).Date;
        }

        public static double ZeroIfNaN(this double val)
        {
            return double.IsNaN(val) ? 0 : val;
        }

        public static DateTime ToLocalDateTime(this long unixTimeMilliseconds, string? timeZoneId)
        {
            const string fallbackTimeZoneId = "Eastern Standard Time";
            var resolvedTimeZoneId = string.IsNullOrWhiteSpace(timeZoneId) ? fallbackTimeZoneId : timeZoneId;

            try
            {
                var timeZoneInfo = TZConvert.GetTimeZoneInfo(resolvedTimeZoneId);
                return TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeMilliseconds(unixTimeMilliseconds), timeZoneInfo).DateTime;
            }
            catch
            {
                var fallbackTimeZone = TZConvert.GetTimeZoneInfo(fallbackTimeZoneId);
                return TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeMilliseconds(unixTimeMilliseconds), fallbackTimeZone).DateTime;
            }
        }
    }
}
