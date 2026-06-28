using Domain.Entities.Common;
using Domain.Enums;

namespace Domain.Entities
{
    /// <summary>
    /// A user-submitted tx the backend tracks after handing back a prepared payload,
    /// powering the tx-status UX (POST /transactions/track, GET /transactions/{hash}).
    /// </summary>
    public class IndexedTransaction : BaseEntity
    {
        public string TxHash { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // donate | publish | vote | execute | withdraw | ...
        public TransactionStatus Status { get; set; }
        public string FromAddress { get; set; } = string.Empty;
        public string? CampaignAddress { get; set; }
        public long? BlockNumber { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ConfirmedAt { get; set; }
    }
}
