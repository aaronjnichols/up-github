using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.Data.SqlTypes;

namespace UnifiedPlatform.Models.DocumentProcessingSchema;

public partial class DocumentProcessingDocumentChunk : IModel
{
    [Column(TypeName = "vector(768)")]
    public SqlVector<float>? Embedding { get; set; }
}
