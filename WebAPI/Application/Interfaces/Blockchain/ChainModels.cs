using System.Numerics;
using Domain.Enums;

namespace Application.Interfaces.Blockchain
{
    /// <summary>Authoritative campaign snapshot read live from the chain (getCampaignInfo).</summary>
    public record ChainCampaignInfo(
        CampaignState State,
        BigInteger FundingTarget,
        BigInteger FundedAmount,
        BigInteger SpentAmount,
        BigInteger Snapshot,
        int QuorumPercent,
        DateTime StartAt,
        DateTime? EndAt,
        DateTime? SpendingDeadline,
        int DonorCount,
        int ProposalCount);

    /// <summary>Authoritative donation record read live from the chain (getDonations). The chain
    /// exposes only donor/amount/donatedAt (no tx hash) — enough to heal the activity list when the
    /// event indexer missed a donation (e.g. the campaign was linked after the donation block).</summary>
    public record ChainDonation(
        string Donor,
        BigInteger Amount,
        DateTime DonatedAt);

    /// <summary>A <c>Donated</c> event read by re-scanning logs — unlike the hashless getDonations view,
    /// it carries the originating tx hash + log index. Lets the reconciler upgrade a synthetic backfill
    /// into an authoritative row the UI can deep-link to the transaction on the block explorer.</summary>
    public record ChainDonationLog(
        string Donor,
        BigInteger Amount,
        long BlockNumber,
        int LogIndex,
        string TxHash,
        DateTime DonatedAt);

    /// <summary>A <c>Voted</c> event read by re-scanning logs. The contract has no voter-enumeration
    /// view (the votes mapping is private), so individual vote rows can only come from events — this
    /// lets the reconciler backfill votes the forward indexer missed (campaign linked after the vote
    /// block). Weight isn't in the event; it's the voter's donation, looked up when persisting.</summary>
    public record ChainVote(
        long ProposalId,
        string Voter,
        bool IsFor,
        long BlockNumber,
        string TxHash,
        DateTime VotedAt);

    /// <summary>Authoritative proposal read live from the chain (getProposals).</summary>
    public record ChainProposal(
        long Id,
        BigInteger Amount,
        BigInteger ForVotes,
        BigInteger AgainstVotes,
        DateTime StartAt,
        DateTime EndAt,
        IReadOnlyList<string> IpfsCids,
        ProposalState State);
}
