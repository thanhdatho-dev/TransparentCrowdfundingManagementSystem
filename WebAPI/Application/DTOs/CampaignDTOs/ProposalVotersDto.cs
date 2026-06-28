namespace Application.DTOs.CampaignDTOs
{
    /// <summary>For/against breakdown of a proposal's votes, with summed weights.</summary>
    public class ProposalVotersDto
    {
        public long OnChainProposalId { get; set; }
        public string ForWeight { get; set; } = "0";
        public string AgainstWeight { get; set; } = "0";
        public int ForCount { get; set; }
        public int AgainstCount { get; set; }
        public IReadOnlyList<VoteDto> Votes { get; set; } = [];
    }
}
