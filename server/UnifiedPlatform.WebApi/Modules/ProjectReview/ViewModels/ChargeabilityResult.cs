namespace UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels
{
    public class ChargeabilityResult
    {
        public required string Employee { get; set; }
        public required string LastName { get; set; }
        public required string FirstName { get; set; }
        public required string SupEmp { get; set; }
        public double TargetRatio { get; set; }
        public double ActRatioYest { get; set; }
        public double ActRatioWeek { get; set; }
        public double TotalHrsWeek { get; set; }
        public double ActRatio30Day { get; set; }
        public double ActRatio60Day { get; set; }
        public double ActRatio90Day { get; set; }
        public double ActRatioYTD { get; set; }
        public double RateCost { get; set; }
        public double RateBill { get; set; }
    }
}
