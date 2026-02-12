namespace UnifiedPlatform.WebApi.Modules.PTO.ViewModels
{
    public class PTOCalendarViewModel
    {
        public required List<PTOHistory> Histories { get; set; } = new List<PTOHistory>();
        public required List<PTORequestViewModel> Requests { get; set; } = new List<PTORequestViewModel>();
    }
}
