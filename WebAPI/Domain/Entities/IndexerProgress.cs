namespace Domain.Entities
{
    /// <summary>
    /// SQL-backed block-progress for the indexer. One row per processor key
    /// (e.g. "platform", or a per-campaign key). Not a Guid-keyed aggregate.
    /// </summary>
    public class IndexerProgress
    {
        public string ProcessorKey { get; set; } = string.Empty;
        public long LastProcessedBlock { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
