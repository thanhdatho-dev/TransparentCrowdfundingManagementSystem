using System.Numerics;
using Domain.Entities.Common;
using Domain.Enums;

namespace Domain.Entities
{
    /// <summary>Indexer projection of a campaign proposal (mutable: tallies + state evolve).</summary>
    public class Proposal : BaseEntity
    {
        public Guid CampaignId { get; private set; }
        public Campaign? Campaign { get; private set; }
        public long OnChainProposalId { get; private set; }
        public BigInteger Amount { get; private set; }
        public BigInteger ForVotes { get; private set; }
        public BigInteger AgainstVotes { get; private set; }
        public DateTime StartAt { get; private set; }
        public DateTime EndAt { get; private set; }
        public ProposalState State { get; private set; }
        /// <summary>JSON array of the proposal's IPFS CIDs (the contract's <c>bytes[]</c>).</summary>
        public string IpfsCidsJson { get; private set; } = "[]";

        public IList<Vote> Votes { get; private set; } = [];

        private Proposal() { } // EF

        public static Proposal Index(
            Guid campaignId, long onChainProposalId, BigInteger amount,
            DateTime startAt, DateTime endAt, string ipfsCidsJson)
            => new()
            {
                CampaignId = campaignId,
                OnChainProposalId = onChainProposalId,
                Amount = amount,
                StartAt = startAt,
                EndAt = endAt,
                State = ProposalState.VOTING,
                IpfsCidsJson = ipfsCidsJson
            };

        public void UpdateTally(BigInteger forVotes, BigInteger againstVotes)
        {
            ForVotes = forVotes;
            AgainstVotes = againstVotes;
        }

        public void SetAmount(BigInteger amount) => Amount = amount;

        public void SetState(ProposalState state) => State = state;

        /// <summary>
        /// The outcome this proposal resolves to right now — computed off-chain, mirroring the contract's
        /// <c>_syncProposalState</c> EXACTLY. The on-chain state is LAZY (only flips to APPROVED/FAIL on a
        /// state-touching tx), and the DB caches that raw lazy state; this derives the real state so callers
        /// don't treat a past-deadline or already-decided proposal as still VOTING.
        ///   required = fundedAmount * quorumPercent / 100 (the FOR-vote approval threshold)
        ///   • APPROVED the instant forVotes ≥ required (forVotes only grows → locked).
        ///   • FAIL once approval is unreachable (fundedAmount − againstVotes &lt; required) or the window closed.
        ///   • otherwise still VOTING.
        /// Non-VOTING states are already final and pass through unchanged.
        /// </summary>
        public ProposalState EffectiveState(BigInteger fundedAmount, int quorumPercent, DateTime utcNow)
        {
            if (State != ProposalState.VOTING) return State;

            var required = fundedAmount * quorumPercent / 100;
            if (required > BigInteger.Zero && ForVotes >= required) return ProposalState.APPROVED;
            if (fundedAmount - AgainstVotes < required || utcNow >= EndAt) return ProposalState.FAIL;
            return ProposalState.VOTING;
        }

        /// <summary>
        /// Overwrite the proposal with the authoritative on-chain values (from getProposals).
        /// Unlike the event handlers, this carries the fields events don't: amount, ipfsCIDs,
        /// and the exact for/against tallies.
        /// </summary>
        public void Reconcile(
            BigInteger amount, BigInteger forVotes, BigInteger againstVotes,
            DateTime startAt, DateTime endAt, string ipfsCidsJson, ProposalState state)
        {
            Amount = amount;
            ForVotes = forVotes;
            AgainstVotes = againstVotes;
            StartAt = startAt;
            EndAt = endAt;
            IpfsCidsJson = ipfsCidsJson;
            State = state;
        }
    }
}
