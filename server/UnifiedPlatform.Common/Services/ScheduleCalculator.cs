using System.Text.Json;
using TimeZoneConverter;

namespace UnifiedPlatform.Common.Services
{
    /// <summary>
    /// Utility for calculating next execution times for scheduled email subscriptions.
    /// </summary>
    public static class ScheduleCalculator
    {
        private static readonly JsonSerializerOptions CaseInsensitiveJsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        /// <summary>
        /// Calculates the next execution time for a scheduled subscription.
        /// </summary>
        /// <param name="scheduleConfigJson">JSON string containing schedule configuration with type (daily/weekly/monthly), hour, minute, and optional daysOfWeek or dayOfMonth</param>
        /// <param name="timeZoneId">IANA timezone ID (e.g., "America/New_York")</param>
        /// <param name="afterUtcMs">Optional Unix milliseconds timestamp to calculate after. If not provided, uses current UTC time.</param>
        /// <returns>Unix milliseconds timestamp of next execution in UTC, or null if calculation fails</returns>
        public static long? CalculateNextExecutionUtc(string scheduleConfigJson, string timeZoneId, long? afterUtcMs = null)
        {
            try
            {
                var config = JsonSerializer.Deserialize<ScheduleConfig>(scheduleConfigJson, CaseInsensitiveJsonOptions);
                if (config == null)
                    return null;

                // Get the reference time
                DateTimeOffset referenceTime;
                if (afterUtcMs.HasValue)
                {
                    referenceTime = DateTimeOffset.FromUnixTimeMilliseconds(afterUtcMs.Value);
                }
                else
                {
                    referenceTime = DateTimeOffset.UtcNow;
                }

                // Convert IANA timezone to TimeZoneInfo
                TimeZoneInfo timeZone;
                try
                {
                    timeZone = TZConvert.GetTimeZoneInfo(timeZoneId);
                }
                catch
                {
                    return null;
                }

                // Convert reference time to user's local timezone
                var userLocalTime = TimeZoneInfo.ConvertTime(referenceTime, timeZone);
                var referenceDate = userLocalTime.Date;
                var referenceDateTime = userLocalTime.DateTime;

                DateTime? nextExecutionLocal = null;

                if (config.Type == "daily")
                {
                    nextExecutionLocal = CalculateDailyExecution(referenceDateTime, config.Hour, config.Minute);
                }
                else if (config.Type == "weekly" && config.DaysOfWeek != null && config.DaysOfWeek.Length > 0)
                {
                    nextExecutionLocal = CalculateWeeklyExecution(referenceDateTime, config.DaysOfWeek, config.Hour, config.Minute);
                }
                else if (config.Type == "monthly" && config.DayOfMonth.HasValue)
                {
                    nextExecutionLocal = CalculateMonthlyExecution(referenceDateTime, config.DayOfMonth.Value, config.Hour, config.Minute);
                }

                if (nextExecutionLocal == null)
                    return null;

                // Convert back to UTC
                var userLocalOffset = timeZone.GetUtcOffset(nextExecutionLocal.Value);
                var utcTime = nextExecutionLocal.Value.Subtract(userLocalOffset);

                return (long)new DateTimeOffset(utcTime, TimeSpan.Zero).ToUnixTimeMilliseconds();
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Calculates the next daily execution time.
        /// </summary>
        private static DateTime? CalculateDailyExecution(DateTime referenceDateTime, int hour, int minute)
        {
            var candidateTime = referenceDateTime.Date.AddHours(hour).AddMinutes(minute);

            if (candidateTime > referenceDateTime)
            {
                return candidateTime;
            }

            // If it's in the past, schedule for tomorrow
            return candidateTime.AddDays(1);
        }

        /// <summary>
        /// Calculates the next weekly execution time based on ISO day of week (1=Monday, 7=Sunday).
        /// </summary>
        private static DateTime? CalculateWeeklyExecution(DateTime referenceDateTime, int[] daysOfWeek, int hour, int minute)
        {
            if (daysOfWeek == null || daysOfWeek.Length == 0)
                return null;

            // Sort the days of week to find the next one
            var sortedDays = daysOfWeek.OrderBy(x => x).ToList();

            // Get ISO day of week (1=Monday, 7=Sunday)
            int currentIsoDayOfWeek = (int)referenceDateTime.DayOfWeek;
            if (currentIsoDayOfWeek == 0)
                currentIsoDayOfWeek = 7; // Sunday is 7 in ISO

            var now = referenceDateTime;

            for (int i = 0; i <= 7; i++)
            {
                var checkDate = now.AddDays(i).Date.AddHours(hour).AddMinutes(minute);

                // Get ISO day of week for this date
                int checkIsoDayOfWeek = (int)checkDate.DayOfWeek;
                if (checkIsoDayOfWeek == 0)
                    checkIsoDayOfWeek = 7;

                if (sortedDays.Contains(checkIsoDayOfWeek))
                {
                    // If it's the same day, check if the time hasn't passed
                    if (i == 0 && checkDate <= referenceDateTime)
                    {
                        continue;
                    }

                    return checkDate;
                }
            }

            return null;
        }

        /// <summary>
        /// Calculates the next monthly execution time.
        /// </summary>
        private static DateTime? CalculateMonthlyExecution(DateTime referenceDateTime, int dayOfMonth, int hour, int minute)
        {
            // Respect the requested day and fall back to the month's last valid day when needed.
            dayOfMonth = Math.Min(dayOfMonth, 31);
            dayOfMonth = Math.Max(dayOfMonth, 1);

            var currentYear = referenceDateTime.Year;
            var currentMonth = referenceDateTime.Month;
            var daysInCurrentMonth = DateTime.DaysInMonth(currentYear, currentMonth);

            // Try to schedule for this month
            try
            {
                var candidateDate = new DateTime(
                    currentYear,
                    currentMonth,
                    Math.Min(dayOfMonth, daysInCurrentMonth),
                    hour,
                    minute,
                    0);
                if (candidateDate > referenceDateTime)
                {
                    return candidateDate;
                }
            }
            catch
            {
                // Day doesn't exist in this month (e.g., Feb 30)
            }

            // Try next month
            var nextMonth = referenceDateTime.AddMonths(1);
            try
            {
                var daysInNextMonth = DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month);
                var dayToUse = Math.Min(dayOfMonth, daysInNextMonth);
                var nextMonthDate = new DateTime(nextMonth.Year, nextMonth.Month, dayToUse, hour, minute, 0);
                return nextMonthDate;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Schedule configuration model for deserialization.
        /// </summary>
        private class ScheduleConfig
        {
            public string Type { get; set; } = "";
            public int[] DaysOfWeek { get; set; } = [];
            public int? DayOfMonth { get; set; }
            public int Hour { get; set; }
            public int Minute { get; set; }
        }
    }
}
