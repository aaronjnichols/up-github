namespace UnifiedPlatform.Data.Compare.Models
{
    internal sealed class AppSettings
    {
        public ConnectionStringsSettings ConnectionStrings { get; set; } = new();
        public DataProjectSettings DataProject { get; set; } = new();
    }

    internal sealed class ConnectionStringsSettings
    {
        public string LocalDatabase { get; set; } = string.Empty;
    }

    internal sealed class DataProjectSettings
    {
        public string SqlProjPath { get; set; } = @"..\UnifiedPlatform.Data\UnifiedPlatform.Data.sqlproj";
    }
}
