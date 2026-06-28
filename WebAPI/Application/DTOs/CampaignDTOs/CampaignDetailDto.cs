namespace Application.DTOs.CampaignDTOs
{
    /// <summary>Detail-page campaign data (cached mirror of getCampaignInfo + metadata).</summary>
    public class CampaignDetailDto
    {
        public Guid Id { get; set; }
        public string? Address { get; set; }
        /// <summary>Chain the campaign lives on (0 until linked on-chain).</summary>
        public int ChainId { get; set; }
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string Category { get; set; } = null!;
        public string CreatorWalletAddress { get; set; } = null!;

        /// <summary>
        /// Unified lifecycle status for clients: DRAFT | PENDING | REJECTED | PUBLISHABLE (web2-only),
        /// then FUNDING | ACTIVE | SUSPENDED | COMPLETED | FAIL | EXPIRED once published on-chain.
        /// Prefer this single field over combining Web2Status + State below.
        /// </summary>
        public string Status { get; set; } = null!;

        public string Web2Status { get; set; } = null!;
        public string ModerationStatus { get; set; } = null!;
        public string State { get; set; } = null!;           // effective on-chain state
        public string ChainState { get; set; } = null!;       // raw last-indexed chain state

        public string FundingTarget { get; set; } = "0";
        public string FundedAmount { get; set; } = "0";
        public string SpentAmount { get; set; } = "0";
        public double ProgressPercent { get; set; }
        public int QuorumPercent { get; set; }
        public int DonorCount { get; set; }
        public int ProposalCount { get; set; }

        public DateTime? StartAt { get; set; }
        public DateTime? EndAt { get; set; }
        public DateTime? SpendingDeadline { get; set; }
        public DateTime? PublishedAt { get; set; }

        public IReadOnlyList<string> Images { get; set; } = [];
    }
}
