namespace UnifiedPlatform.Common.Configuration
{
    public record DocumentProcessorConfig
    {
        public string ContainerName { get; set; } = "docproc";
        public string CompleteContainerName { get; set; } = "docproc-complete";
        public string QueueName { get; set; } = "docproc";
        public string EmbeddingQueueName { get; set; } = "embedding";
    }
}
