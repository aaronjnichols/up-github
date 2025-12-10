namespace UnifiedPlatform.Common.Models
{
    public class FileContent
    {
        public required string FileName { get; set; }
        public required string ContentType { get; set; }
        public IEnumerable<byte> Bytes { get; set; } = new List<byte>();
    }
}
