namespace UnifiedPlatform.Models
{
    internal interface IModel
    {
        long CreatedUtc { get; set; }
        string CreatedBy { get; set; }
        long ModifiedUtc { get; set; }
        string ModifiedBy { get; set; }
        bool IsDeleted { get; set; }
    }
}
