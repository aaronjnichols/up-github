namespace UnifiedPlatform.Common.Services
{
    /// <summary>
    /// Defines the interface for generating subscription reports for email distribution.
    /// Each module that supports email subscriptions implements this interface.
    /// </summary>
    public interface ISubscriptionReportGenerator
    {
        /// <summary>
        /// Gets the module code for this report generator.
        /// Must match the ModuleCode in EmailSubscription records.
        /// </summary>
        string ModuleCode { get; }

        /// <summary>
        /// Generates a subscription report based on filter configuration.
        /// </summary>
        /// <param name="filterConfigJson">JSON string containing module-specific filter configuration</param>
        /// <param name="rollingWindowDays">Number of days back to include data from</param>
        /// <param name="subscriberDisplayName">Display name of the subscriber, for use in personalizing the report</param>
        /// <param name="timeZoneId">Timezone identifier for anchoring the reporting window</param>
        /// <param name="generatedAtUtc">Unix milliseconds timestamp representing when the report was generated</param>
        /// <returns>A SubscriptionReportResult containing the subject, HTML body, and record count</returns>
        Task<SubscriptionReportResult> GenerateReportAsync(
            string filterConfigJson,
            int rollingWindowDays,
            string subscriberDisplayName,
            string timeZoneId,
            long generatedAtUtc);
    }

    /// <summary>
    /// Result from generating a subscription report.
    /// </summary>
    public class SubscriptionReportResult
    {
        /// <summary>
        /// Subject line for the email.
        /// </summary>
        public required string Subject { get; set; }

        /// <summary>
        /// HTML body content for the email.
        /// </summary>
        public required string HtmlBody { get; set; }

        /// <summary>
        /// Number of records/rows in the generated report.
        /// </summary>
        public required int MatchingRecordCount { get; set; }
    }
}
