namespace Application.DTOs.CampaignDTOs
{
    /// <summary>A single indexed governance vote. Weight is a base-unit (6-decimal) string.</summary>
    public class VoteDto
    {
        public Guid ProposalId { get; set; }
        public Guid CampaignId { get; set; }
        /// <summary>Chain the vote's campaign lives on (0 if unknown) — for the right explorer link.</summary>
        public int ChainId { get; set; }
        public string VoterWalletAddress { get; set; } = null!;
        public bool IsFor { get; set; }
        public string Weight { get; set; } = "0";
        public DateTime VotedAt { get; set; }
        public string TxHash { get; set; } = null!;
    }
}
