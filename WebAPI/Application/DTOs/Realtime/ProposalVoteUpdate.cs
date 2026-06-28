namespace Application.DTOs.Realtime
{
    /// <summary>Pushed when a vote changes a proposal's tally.</summary>
    public class ProposalVoteUpdate
    {
        public string Address { get; set; } = null!;
        public long OnChainProposalId { get; set; }
        public string ForVotes { get; set; } = "0";
        public string AgainstVotes { get; set; } = "0";
        public int QuorumPercent { get; set; }
        public string State { get; set; } = null!;
    }
}
