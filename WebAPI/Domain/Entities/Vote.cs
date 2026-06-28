using System.Numerics;
using Domain.Entities.Common;

namespace Domain.Entities
{
    /// <summary>Indexer projection of a <c>Voted</c> event. One per (proposal, voter).</summary>
    public class Vote : BaseEntity
    {
        public Guid ProposalId { get; private set; }
        public Proposal? Proposal { get; private set; }
        public Guid CampaignId { get; private set; }
        public string VoterWalletAddress { get; private set; } = string.Empty;
        public bool IsFor { get; private set; }
        public BigInteger Weight { get; private set; }
        public DateTime VotedAt { get; private set; }
        public string TxHash { get; private set; } = string.Empty;

        private Vote() { } // EF

        public static Vote Index(
            Guid proposalId, Guid campaignId, string voter, bool isFor,
            BigInteger weight, DateTime votedAt, string txHash)
            => new()
            {
                ProposalId = proposalId,
                CampaignId = campaignId,
                VoterWalletAddress = voter.ToLowerInvariant(),
                IsFor = isFor,
                Weight = weight,
                VotedAt = votedAt,
                TxHash = txHash.ToLowerInvariant()
            };
    }
}
