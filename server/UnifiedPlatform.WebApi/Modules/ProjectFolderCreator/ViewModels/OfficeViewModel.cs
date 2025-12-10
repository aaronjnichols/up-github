namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels
{
    public class OfficeViewModel
    {
        public int Id { get; set; }
        public required string Name { get; set; }
    }

    public class OfficeDetailViewModel
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public List<ServerViewModel> Servers { get; set; } = new();
    }

    public class CreateOfficeRequest
    {
        public required string Name { get; set; }
    }

    public class UpdateOfficeRequest
    {
        public required string Name { get; set; }
    }
}
