namespace Application.DTOs.CampaignDTOs
{
    /// <summary>A spending proposal with its live tally and quorum progress.</summary>
    public class ProposalDto
    {
        public Guid Id { get; set; }
        public Guid CampaignId { get; set; }
        public long OnChainProposalId { get; set; }
        public string Amount { get; set; } = "0";
        public string ForVotes { get; set; } = "0";
        public string AgainstVotes { get; set; } = "0";
        public DateTime StartAt { get; set; }
        public DateTime EndAt { get; set; }
        /// <summary>Effective outcome: resolved to APPROVED/FAIL as soon as quorum is reached
        /// (participation ≥ quorum%, then the 60% approval threshold), not only after <see cref="EndAt"/>.
        /// Mirrors what the contract's <c>finalizeProposal</c> will compute. Render this.</summary>
        public string State { get; set; } = null!;
        /// <summary>Raw on-chain state as last indexed (VOTING until finalized on-chain). Drives the
        /// voting window + execute gating on the client (finalize/withdraw only run after EndAt).</summary>
        public string ChainState { get; set; } = null!;
        public IReadOnlyList<string> IpfsCids { get; set; } = [];

        public int QuorumPercent { get; set; }
        /// <summary>0–100: participated weight (for + against) against the quorum threshold.</summary>
        public double QuorumProgress { get; set; }
    }
}
