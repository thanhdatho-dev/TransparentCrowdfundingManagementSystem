namespace Application.DTOs.CampaignDTOs
{
    /// <summary>A single indexed donation activity. Amount is a base-unit (6-decimal) string.</summary>
    public class DonationDto
    {
        public Guid Id { get; set; }
        public Guid CampaignId { get; set; }
        /// <summary>Chain the donation's campaign lives on (0 if unknown) — for the right explorer link.</summary>
        public int ChainId { get; set; }
        public string CampaignAddress { get; set; } = null!;
        public string DonorWalletAddress { get; set; } = null!;
        public string Amount { get; set; } = "0";
        public DateTime DonatedAt { get; set; }
        public string TxHash { get; set; } = null!;
        public long BlockNumber { get; set; }
    }
}
