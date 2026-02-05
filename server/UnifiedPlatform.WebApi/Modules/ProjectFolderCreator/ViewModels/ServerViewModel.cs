using System.Text.Json.Serialization;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels
{
    public class ServerViewModel
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public string? Alias { get; set; }
        public required string BaseDirectory { get; set; }
        public required int OfficeId { get; set; }

        [JsonPropertyName("isParentFolderRequired")]
        public bool IsParentFolderRequired { get; set; }

        public string? ScriptPath { get; set; }

        public required OfficeViewModel Office { get; set; }
    }

    public class ServerDetailViewModel
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public string? Alias { get; set; }
        public required string BaseDirectory { get; set; }
        public int OfficeId { get; set; }

        [JsonPropertyName("isParentFolderRequired")]
        public bool IsParentFolderRequired { get; set; }

        public string? ScriptPath { get; set; }

        public required string OfficeName { get; set; }
        public List<StandardViewModel> Standards { get; set; } = new();
    }

    public class CreateServerRequest
    {
        public required string Name { get; set; }
        public string? Alias { get; set; }
        public required string BaseDirectory { get; set; }
        public int OfficeId { get; set; }

        [JsonPropertyName("isParentFolderRequired")]
        public bool IsParentFolderRequired { get; set; }

        public string? ScriptPath { get; set; }
    }

    public class UpdateServerRequest
    {
        public required string Name { get; set; }
        public string? Alias { get; set; }
        public required string BaseDirectory { get; set; }
        public int OfficeId { get; set; }

        [JsonPropertyName("isParentFolderRequired")]
        public bool IsParentFolderRequired { get; set; }

        public string? ScriptPath { get; set; }
    }

    public class ServerStandardRequest
    {
        public int StandardId { get; set; }
    }

    public class ValidateScriptRequest
    {
        public required string ScriptPath { get; set; }
    }
}
