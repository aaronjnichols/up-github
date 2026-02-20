namespace UnifiedPlatform.Data.Compare.Models
{
    internal enum ChangeType
    {
        Create,
        Alter,
        Drop
    }

    internal sealed class SchemaChange
    {
        public ChangeType ChangeType { get; init; }
        public string ObjectType { get; init; } = string.Empty;
        public string ObjectName { get; init; } = string.Empty;
        public bool CausesDataLoss { get; init; }
    }
}
