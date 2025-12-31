namespace UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels
{
    public class ChargeabilityWeekSummaries
    {
        public class ChargeabilityWeekSummary
        {
            public required string Employee { get; set; }
            public required string FirstName { get; set; }
            public required string LastName { get; set; }
            public double TargetRatio { get; set; }
            public double StandardHours { get; set; }
            public required string ChargeType { get; set; }
            public double Hours { get; set; }
            public DateTime StartDate { get; set; }
            public DateTime EndDate { get; set; }
            public required string Label { get; set; }
            public required string Table { get; set; }
            public double BillRate { get; set; }
        }

        public class ChargeabilityWeekSummaryGrouped
        {
            public required string Employee { get; set; }
            public required string FirstName { get; set; }
            public required string LastName { get; set; }
            public double TargetRatio { get; set; }
            public double StandardHours { get; set; }
            public double CurrentWeekIndirect { get; set; }
            public double CurrentWeekDirect { get; set; }
            public double CurrentWeekRatio { get; set; }
            public double LastWeekIndirect { get; set; }
            public double LastWeekDirect { get; set; }
            public double LastWeekRatio { get; set; }
            public double TwoWeeksAgoIndirect { get; set; }
            public double TwoWeeksAgoDirect { get; set; }
            public double TwoWeeksAgoRatio { get; set; }
            public double ThreeWeeksAgoIndirect { get; set; }
            public double ThreeWeeksAgoDirect { get; set; }
            public double ThreeWeeksAgoRatio { get; set; }
            public double FourWeeksAgoIndirect { get; set; }
            public double FourWeeksAgoDirect { get; set; }
            public double FourWeeksAgoRatio { get; set; }
            public double CurrentPeriodIndirect { get; set; }
            public double CurrentPeriodDirect { get; set; }
            public double CurrentPeriodRatio { get; set; }
            public double YearToDateIndirect { get; set; }
            public double YearToDateDirect { get; set; }
            public double YearToDateRatio { get; set; }
            public double CostRate { get; set; }
            public double BillRate { get; set; }
            public double Multiplier { get; set; }
        }
    }
}
