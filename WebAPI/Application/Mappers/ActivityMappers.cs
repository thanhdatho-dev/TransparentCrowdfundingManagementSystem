using System.Numerics;
using System.Text.Json;
using Application.DTOs.CampaignDTOs;
using Domain.Entities;
using Domain.Enums;

namespace Application.Mappers
{
    /// <summary>Maps indexer projections (donations, proposals, votes) to their API DTOs.</summary>
    public static class ActivityMappers
    {
        public static DonationDto ToDto(this Donation d, int chainId = 0) => new()
        {
            Id = d.Id,
            CampaignId = d.CampaignId,
            ChainId = chainId,
            CampaignAddress = d.CampaignAddress,
            DonorWalletAddress = d.DonorWalletAddress,
            Amount = d.Amount.ToString(),
            DonatedAt = d.DonatedAt,
            TxHash = d.TxHash,
            BlockNumber = d.BlockNumber
        };

        public static VoteDto ToDto(this Vote v, int chainId = 0) => new()
        {
            ProposalId = v.ProposalId,
            CampaignId = v.CampaignId,
            ChainId = chainId,
            VoterWalletAddress = v.VoterWalletAddress,
            IsFor = v.IsFor,
            Weight = v.Weight.ToString(),
            VotedAt = v.VotedAt,
            TxHash = v.TxHash
        };

        // Mirror the campaign contract's governance constants (Campaign.sol):
        //   quorumRequired = snapshot * quorumPercent / 100   (measured against PARTICIPATED weight)
        //   passed         = approveShareBp > APPROVAL_THRESHOLD_BP   (approve must exceed 60%)
        private const int ApprovalThresholdBp = 6_000; // Campaign.APPROVAL_THRESHOLD_BP
        private const int BasisPoints = 10_000;        // Campaign.BASIS_POINTS

        /// <summary>
        /// Maps a proposal + the campaign's quorum context. Quorum progress is total PARTICIPATION
        /// (for + against) against the threshold — matching the contract, where quorum is met by
        /// participated weight, not approvals alone. <paramref name="utcNow"/> only matters for a
        /// quorum that's never reached (a closed window then resolves to FAIL).
        /// </summary>
        public static ProposalDto ToDto(this Proposal p, int quorumPercent, BigInteger snapshot, DateTime utcNow) => new()
        {
            Id = p.Id,
            CampaignId = p.CampaignId,
            OnChainProposalId = p.OnChainProposalId,
            Amount = p.Amount.ToString(),
            ForVotes = p.ForVotes.ToString(),
            AgainstVotes = p.AgainstVotes.ToString(),
            StartAt = p.StartAt,
            EndAt = p.EndAt,
            State = EffectiveState(p, snapshot, quorumPercent, utcNow).ToString(),
            ChainState = p.State.ToString(),
            IpfsCids = ParseCids(p.IpfsCidsJson),
            QuorumPercent = quorumPercent,
            QuorumProgress = QuorumProgress(p.ForVotes + p.AgainstVotes, snapshot, quorumPercent)
        };

        /// <summary>
        /// The outcome the proposal resolves to, computed off-chain for display. On-chain,
        /// <c>finalizeProposal</c> can only run once the voting window closes, but the result is
        /// already determined the moment quorum is reached — so we surface it immediately rather than
        /// waiting for <c>endAt</c>. Mirrors the contract exactly: quorum is met when PARTICIPATED
        /// weight (for + against) ≥ quorum% of the snapshot, then it's APPROVED iff the approve share
        /// exceeds the 60% approval threshold, otherwise FAIL. A window that closes without ever
        /// reaching quorum also resolves to FAIL. PASSED/FAILED/EXECUTED states are already final.
        /// </summary>
        private static ProposalState EffectiveState(Proposal p, BigInteger snapshot, int quorumPercent, DateTime utcNow)
        {
            if (p.State != ProposalState.VOTING) return p.State;

            var required = snapshot * quorumPercent / 100;
            var participated = p.ForVotes + p.AgainstVotes;

            // Quorum reached → the result is decided now, regardless of the deadline.
            if (required > BigInteger.Zero && participated >= required)
            {
                var approved = p.ForVotes * BasisPoints / participated > ApprovalThresholdBp;
                return approved ? ProposalState.APPROVED : ProposalState.FAIL;
            }

            // Quorum not reached: a closed window can no longer get there → FAIL; otherwise still open.
            return utcNow >= p.EndAt ? ProposalState.FAIL : ProposalState.VOTING;
        }

        private static IReadOnlyList<string> ParseCids(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return [];
            try { return JsonSerializer.Deserialize<List<string>>(json) ?? []; }
            catch (JsonException) { return []; }
        }

        /// <summary>0–100: participated weight (for + against) against the quorum threshold.</summary>
        private static double QuorumProgress(BigInteger participated, BigInteger snapshot, int quorumPercent)
        {
            if (snapshot <= BigInteger.Zero || quorumPercent <= 0) return 0;
            var required = snapshot * quorumPercent / 100;
            if (required <= BigInteger.Zero) return 0;
            var pct = (double)participated / (double)required * 100d;
            return Math.Round(Math.Min(pct, 100d), 2);
        }
    }
}
