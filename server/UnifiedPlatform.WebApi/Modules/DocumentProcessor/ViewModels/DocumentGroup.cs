namespace UnifiedPlatform.WebApi.Modules.DocumentProcessor.ViewModels
{
    public class CreateDocumentGroupRequest
    {
        public string Name { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string? SearchHint { get; set; }
    }

    public class UpdateDocumentGroupRequest
    {
        public string Name { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string? SearchHint { get; set; }
        public bool IsActive { get; set; }
    }

    public class DocumentGroupResponse
    {
        public int Id { get; set; }
        public Guid Code { get; set; }
        public string Name { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string? SearchHint { get; set; }
        public bool IsActive { get; set; }
        public long CreatedUtc { get; set; }
    }

    public class DocumentResponse
    {
        public int Id { get; set; }
        public string FileName { get; set; } = null!;
        public string FileUrl { get; set; } = null!;
        public string FileType { get; set; } = null!;
        public long FileSize { get; set; }
        public long? ChunkingStartUtc { get; set; }
        public long? ChunkingEndUtc { get; set; }
        public long? EmbedStartUtc { get; set; }
        public long? EmbedEndUtc { get; set; }
        public long CreatedUtc { get; set; }
    }
}
