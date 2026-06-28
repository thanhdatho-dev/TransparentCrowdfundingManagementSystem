namespace Application.DTOs.CampaignDTOs
{
    /// <summary>Card-level campaign data for discovery lists. Amounts are base-unit strings.</summary>
    public class CampaignSummaryDto
    {
        public Guid Id { get; set; }
        public string? Address { get; set; }
        /// <summary>Chain the campaign lives on (0 until linked on-chain).</summary>
        public int ChainId { get; set; }
        public string Title { get; set; } = null!;
        public string Category { get; set; } = null!;
        public string CreatorWalletAddress { get; set; } = null!;
        /// <summary>Unified lifecycle status (see CampaignDetailDto.Status for the full value set).</summary>
        public string Status { get; set; } = null!;
        public string State { get; set; } = null!;           // effective on-chain state
        public string FundingTarget { get; set; } = "0";
        public string FundedAmount { get; set; } = "0";
        public double ProgressPercent { get; set; }
        public int DonorCount { get; set; }
        public DateTime? EndAt { get; set; }
        public string? CoverImageUrl { get; set; }
    }
}
