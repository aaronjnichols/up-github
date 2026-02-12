
namespace UnifiedPlatform.Common.Services
{
    public record PythonModuleOptions
    {
        public required string WorkingDirectory { get; init; }
        public required string PythonPath { get; init; }
        public required string ModuleName { get; init; }
        public required string Arguments { get; init; }
        public required Action<string> OnOutput { get; init; }
        public required Action<string> OnError { get; init; }
        public CancellationToken? StoppingToken { get; init; }
    }
}
