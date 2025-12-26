namespace UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels
{
    public class CardDateRangeFilterViewModel
    {
        public int Id { get; set; }
        public int CardId { get; set; }
        public long StartDateUtc { get; set; }
        public long EndDateUtc { get; set; }
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = null!;
        public long ModifiedUtc { get; set; }
        public string ModifiedBy { get; set; } = null!;
    }
}
