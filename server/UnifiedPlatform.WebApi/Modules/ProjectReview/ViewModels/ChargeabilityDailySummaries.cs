namespace UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels
{
    public class ChargeabilityDailySummaries
    {
        public class ChargeabilityDailySummary
        {
            public required string Employee { get; set; }
            public required string FirstName { get; set; }
            public required string LastName { get; set; }
            public double TargetRatio { get; set; }
            public double StandardHours { get; set; }
            public required string ChargeType { get; set; }
            public double Hours { get; set; }
            public required string Table { get; set; }
            public double BillRate { get; set; }
            public DateTime TransDate { get; set; }
            public required string SupervisorFirstName { get; set; }
            public required string SupervisorLastName { get; set; }
        }

        public class ChargeabilityDailySummaryResult
        {
            public required string Employee { get; set; }
            public required string FirstName { get; set; }
            public required string LastName { get; set; }
            public double TargetRatio { get; set; }
            public double StandardHours { get; set; }
            public required string ChargeType { get; set; }
            public double TotalHours { get; set; }
            public required string Table { get; set; }
            public double BillRate { get; set; }
            public required string SupervisorFirstName { get; set; }
            public required string SupervisorLastName { get; set; }
            public double Monday { get; set; }
            public double Tuesday { get; set; }
            public double Wednesday { get; set; }
            public double Thursday { get; set; }
            public double Friday { get; set; }
            public double Saturday { get; set; }
            public double Sunday { get; set; }
        }
    }
}
