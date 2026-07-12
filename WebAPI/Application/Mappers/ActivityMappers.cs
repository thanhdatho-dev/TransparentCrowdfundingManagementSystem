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

        /// <summary>
        /// Maps a proposal + the campaign's voting context. The approval threshold and progress are
        /// measured against <paramref name="fundedAmount"/> — the total donated weight that votes are
        /// weighted by — exactly as the contract's <c>_forVotesRequired = fundedAmount * quorumPercent
        /// / 100</c>. (NOT the balance snapshot, which also holds the creator's deposit fee and shrinks
        /// as proposals execute.) <paramref name="utcNow"/> only matters for a proposal whose window
        /// closes without approval (then FAIL).
        /// </summary>
        public static ProposalDto ToDto(this Proposal p, int quorumPercent, BigInteger fundedAmount, DateTime utcNow) => new()
        {
            Id = p.Id,
            CampaignId = p.CampaignId,
            OnChainProposalId = p.OnChainProposalId,
            Amount = p.Amount.ToString(),
            ForVotes = p.ForVotes.ToString(),
            AgainstVotes = p.AgainstVotes.ToString(),
            StartAt = p.StartAt,
            EndAt = p.EndAt,
            State = p.EffectiveState(fundedAmount, quorumPercent, utcNow).ToString(),
            ChainState = p.State.ToString(),
            IpfsCids = ParseCids(p.IpfsCidsJson),
            QuorumPercent = quorumPercent,
            QuorumProgress = ApprovalShare(p.ForVotes, fundedAmount)
        };

        private static IReadOnlyList<string> ParseCids(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return [];
            try { return JsonSerializer.Deserialize<List<string>>(json) ?? []; }
            catch (JsonException) { return []; }
        }

        /// <summary>0–100: the FOR-vote share of total donated weight (forVotes / fundedAmount). This
        /// is the figure compared directly to the QuorumPercent threshold the UI shows ("need 60%"):
        /// the proposal is APPROVED once this share reaches quorumPercent. Against votes are shown
        /// separately in the tally, not here.</summary>
        private static double ApprovalShare(BigInteger forVotes, BigInteger fundedAmount)
        {
            if (fundedAmount <= BigInteger.Zero) return 0;
            var pct = (double)forVotes / (double)fundedAmount * 100d;
            return Math.Round(Math.Min(pct, 100d), 2);
        }
    }
}
