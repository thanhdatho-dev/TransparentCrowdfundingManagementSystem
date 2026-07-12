using Domain.Entities;
using Domain.Interfaces.Repositories;
using Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class ProposalRepository(ApplicationDbContext context) : IProposalRepository
    {
        private readonly ApplicationDbContext _context = context;

        public Task<Proposal?> GetCurrentByCampaignAsync(Guid campaignId, CancellationToken ct = default) =>
            _context.Proposals.AsNoTracking()
                .Where(p => p.CampaignId == campaignId)
                .OrderByDescending(p => p.OnChainProposalId)
                .FirstOrDefaultAsync(ct);

        public async Task<IReadOnlyList<Proposal>> ListByCampaignAsync(Guid campaignId, CancellationToken ct = default) =>
            await _context.Proposals.AsNoTracking()
                .Where(p => p.CampaignId == campaignId)
                .OrderByDescending(p => p.OnChainProposalId)
                .ToListAsync(ct).ConfigureAwait(false);

        public Task<Proposal?> GetByCampaignAndOnChainIdAsync(Guid campaignId, long onChainId, CancellationToken ct = default) =>
            _context.Proposals.AsNoTracking()
                .FirstOrDefaultAsync(p => p.CampaignId == campaignId && p.OnChainProposalId == onChainId, ct);

        public Task<Proposal?> GetForUpdateAsync(Guid campaignId, long onChainId, CancellationToken ct = default) =>
            _context.Proposals.FirstOrDefaultAsync(p => p.CampaignId == campaignId && p.OnChainProposalId == onChainId, ct);

        public async Task AddAsync(Proposal proposal, CancellationToken ct = default) =>
            await _context.Proposals.AddAsync(proposal, ct).ConfigureAwait(false);

        public async Task AddVoteAsync(Vote vote, CancellationToken ct = default) =>
            await _context.Votes.AddAsync(vote, ct).ConfigureAwait(false);

        public async Task<IReadOnlyList<Vote>> ListVotesByProposalAsync(Guid proposalId, CancellationToken ct = default) =>
            await _context.Votes.AsNoTracking()
                .Where(v => v.ProposalId == proposalId)
                .OrderByDescending(v => v.VotedAt)
                .ToListAsync(ct).ConfigureAwait(false);

        public Task<bool> HasVotedAsync(Guid proposalId, string voter, CancellationToken ct = default)
        {
            var addr = voter.ToLowerInvariant();
            return _context.Votes.AsNoTracking()
                .AnyAsync(v => v.ProposalId == proposalId && v.VoterWalletAddress == addr, ct);
        }

        public async Task<(IReadOnlyList<Vote> Items, int Total)> ListVotesByVoterAsync(
            string voter, int page, int pageSize, CancellationToken ct = default)
        {
            var addr = voter.ToLowerInvariant();
            var query = _context.Votes.AsNoTracking()
                .Where(v => v.VoterWalletAddress == addr)
                .OrderByDescending(v => v.VotedAt);

            var (p, size) = Paging.Normalize(page, pageSize);
            var total = await query.CountAsync(ct).ConfigureAwait(false);
            var items = await query.Skip((p - 1) * size).Take(size).ToListAsync(ct).ConfigureAwait(false);
            return (items, total);
        }
    }
}
