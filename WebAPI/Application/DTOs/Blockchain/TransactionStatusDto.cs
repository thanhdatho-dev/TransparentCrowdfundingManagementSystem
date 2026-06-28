namespace Application.DTOs.Blockchain
{
    /// <summary>Tracked status of a user-submitted transaction (pending/confirmed/failed).</summary>
    public class TransactionStatusDto
    {
        public string TxHash { get; set; } = null!;
        public string Type { get; set; } = null!;
        public string Status { get; set; } = null!;
        public string FromAddress { get; set; } = null!;
        public string? CampaignAddress { get; set; }
        public long? BlockNumber { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ConfirmedAt { get; set; }
    }
}
