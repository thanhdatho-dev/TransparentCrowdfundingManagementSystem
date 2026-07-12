using Domain.Entities;

namespace Domain.Interfaces.Repositories
{
    public interface IProposalRepository
    {
        /// <summary>Latest proposal for a campaign (highest on-chain id).</summary>
        Task<Proposal?> GetCurrentByCampaignAsync(Guid campaignId, CancellationToken ct = default);
        /// <summary>All of a campaign's proposals, newest first (full history).</summary>
        Task<IReadOnlyList<Proposal>> ListByCampaignAsync(Guid campaignId, CancellationToken ct = default);
        Task<Proposal?> GetByCampaignAndOnChainIdAsync(Guid campaignId, long onChainId, CancellationToken ct = default);
        /// <summary>Tracked fetch (no AsNoTracking) so Reconcile + SaveChanges persists a tally/state update.</summary>
        Task<Proposal?> GetForUpdateAsync(Guid campaignId, long onChainId, CancellationToken ct = default);
        /// <summary>Add a newly-indexed proposal (immediate post-confirm indexing; dedup by caller).</summary>
        Task AddAsync(Proposal proposal, CancellationToken ct = default);
        /// <summary>Add a newly-indexed vote (immediate post-confirm indexing; dedup by caller via HasVoted).</summary>
        Task AddVoteAsync(Vote vote, CancellationToken ct = default);
        Task<IReadOnlyList<Vote>> ListVotesByProposalAsync(Guid proposalId, CancellationToken ct = default);
        Task<bool> HasVotedAsync(Guid proposalId, string voter, CancellationToken ct = default);
        Task<(IReadOnlyList<Vote> Items, int Total)> ListVotesByVoterAsync(string voter, int page, int pageSize, CancellationToken ct = default);
    }
}
