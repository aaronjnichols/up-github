using System.Text.Json;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.Test.Common.Services;

[TestClass]
public class ScheduleCalculatorTests
{
    [TestMethod]
    public void CalculateNextExecutionUtc_MonthlySchedulePreservesRequestedDay()
    {
        var scheduleConfigJson = JsonSerializer.Serialize(new
        {
            Type = "monthly",
            DayOfMonth = 31,
            Hour = 8,
            Minute = 0,
        });
        var afterUtcMs = new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();

        var nextExecutionUtc = ScheduleCalculator.CalculateNextExecutionUtc(
            scheduleConfigJson,
            "Etc/UTC",
            afterUtcMs);

        Assert.IsNotNull(nextExecutionUtc);
        Assert.AreEqual(
            new DateTimeOffset(2026, 3, 31, 8, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(),
            nextExecutionUtc.Value);
    }
}
