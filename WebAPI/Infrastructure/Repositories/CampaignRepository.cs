using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class CampaignRepository(ApplicationDbContext context) : ICampaignRepository
    {
        private readonly ApplicationDbContext _context = context;

        public Task<Campaign?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            _context.Campaigns.FirstOrDefaultAsync(c => c.Id == id, ct);

        public Task<Campaign?> GetByIdWithImagesAsync(Guid id, CancellationToken ct = default) =>
            _context.Campaigns.Include(c => c.Images).FirstOrDefaultAsync(c => c.Id == id, ct);

        public Task<Campaign?> GetByAddressAsync(string onChainAddress, CancellationToken ct = default)
        {
            var addr = onChainAddress.ToLowerInvariant();
            return _context.Campaigns.FirstOrDefaultAsync(c => c.OnChainAddress == addr, ct);
        }

        public Task<Campaign?> GetDetailByAddressAsync(string onChainAddress, CancellationToken ct = default)
        {
            var addr = onChainAddress.ToLowerInvariant();
            return _context.Campaigns
                .Include(c => c.Images)
                .FirstOrDefaultAsync(c => c.OnChainAddress == addr, ct);
        }

        public async Task<(IReadOnlyList<Campaign> Items, int Total)> ListPublishedAsync(
            CampaignListFilter filter, CancellationToken ct = default)
        {
            // Only PUBLISHED campaigns that aren't banned or moderation-suspended are publicly listed.
            var query = _context.Campaigns
                .AsNoTracking()
                .Where(c => c.Web2Status == CampaignWeb2Status.PUBLISHED
                         && c.ModerationStatus != CampaignModerationStatus.BANNED
                         && c.ModerationStatus != CampaignModerationStatus.SUSPENDED);

            // Public discovery NEVER shows campaigns that effectively failed, expired or were
            // suspended on-chain — they're hidden unconditionally (not just on the default view), so
            // even an explicit ?status=FAIL/EXPIRED/SUSPENDED returns nothing. Effective state is lazy
            // on-chain, so we mirror it here: raw FAIL/EXPIRED/SUSPENDED, plus
            // FUNDING-past-deadline-under-target (→FAIL) and ACTIVE-past-spending-deadline (→EXPIRED).
            var now = DateTime.UtcNow;
            query = query.Where(c =>
                c.ChainState != CampaignState.FAIL &&
                c.ChainState != CampaignState.EXPIRED &&
                c.ChainState != CampaignState.BANNED &&
                !(c.ChainState == CampaignState.FUNDING && c.EndAt < now && c.FundedAmount < c.FundingTarget) &&
                !(c.ChainState == CampaignState.ACTIVE && c.SpendingDeadline != null && c.SpendingDeadline < now));

            // A specific state filter narrows further — but FAIL/EXPIRED stay hidden by the guard above.
            if (filter.State is { } state)
                query = query.Where(c => c.ChainState == state);

            if (filter.Category is { } category)
                query = query.Where(c => c.Category == category);

            var total = await query.CountAsync(ct).ConfigureAwait(false);

            var page = filter.Page < 1 ? 1 : filter.Page;
            var size = filter.PageSize is < 1 or > 100 ? 20 : filter.PageSize;

            var items = await query
                .OrderByDescending(c => c.PublishedAt)
                .Skip((page - 1) * size)
                .Take(size)
                .Include(c => c.Images)
                .ToListAsync(ct)
                .ConfigureAwait(false);

            return (items, total);
        }

        public async Task<(IReadOnlyList<Campaign> Items, int Total)> ListByCreatorAsync(
            string creator, int page, int pageSize, CancellationToken ct = default)
        {
            var addr = creator.ToLowerInvariant();
            var query = _context.Campaigns.AsNoTracking()
                .Where(c => c.CreatorWalletAddress == addr)
                .OrderByDescending(c => c.Created);
            return await PageAsync(query.Include(c => c.Images), page, pageSize, ct).ConfigureAwait(false);
        }

        public async Task<(IReadOnlyList<Campaign> Items, int Total)> ListPublishedByCreatorAsync(
            string creator, int page, int pageSize, CancellationToken ct = default)
        {
            var addr = creator.ToLowerInvariant();
            // Public profile: only published, non-banned campaigns — never expose a creator's
            // drafts/pending/rejected to other users.
            var query = _context.Campaigns.AsNoTracking()
                .Where(c => c.CreatorWalletAddress == addr
                         && c.Web2Status == CampaignWeb2Status.PUBLISHED
                         && c.ModerationStatus != CampaignModerationStatus.BANNED
                         && c.ModerationStatus != CampaignModerationStatus.SUSPENDED)
                .OrderByDescending(c => c.PublishedAt);
            return await PageAsync(query.Include(c => c.Images), page, pageSize, ct).ConfigureAwait(false);
        }

        public async Task<(IReadOnlyList<Campaign> Items, int Total)> ListForReviewAsync(
            CampaignWeb2Status? status, int page, int pageSize, bool newestFirst = true, CancellationToken ct = default)
        {
            var query = _context.Campaigns.AsNoTracking().AsQueryable();
            if (status is { } s)
            {
                query = query.Where(c => c.Web2Status == s);
            }
            else
            {
                // No explicit filter → all review-pipeline states; never DRAFT (not submitted) or
                // PUBLISHED (already public).
                query = query.Where(c =>
                    c.Web2Status == CampaignWeb2Status.PENDING ||
                    c.Web2Status == CampaignWeb2Status.VERIFIED ||
                    c.Web2Status == CampaignWeb2Status.REJECTED);
            }

            var ordered = newestFirst
                ? query.OrderByDescending(c => c.Created)
                : query.OrderBy(c => c.Created);
            return await PageAsync(ordered, page, pageSize, ct).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<Campaign>> ListByCreatorAppealableAsync(string creator, CancellationToken ct = default)
        {
            var addr = creator.ToLowerInvariant();
            // UNDER_APPEAL (window open) OR SUSPENDED (reversible hide the creator can contest), so a
            // directly-suspended campaign — or one auto-suspended after the window — is still appealable.
            return await _context.Campaigns.AsNoTracking()
                .Where(c => c.CreatorWalletAddress == addr
                         && (c.ModerationStatus == CampaignModerationStatus.UNDER_APPEAL
                             || c.ModerationStatus == CampaignModerationStatus.SUSPENDED))
                .OrderByDescending(c => c.AppealDeadline)
                .ToListAsync(ct).ConfigureAwait(false);
        }

        public async Task<IReadOnlyDictionary<CampaignCategory, int>> ListedCategoryCountsAsync(CancellationToken ct = default)
        {
            var counts = await _context.Campaigns.AsNoTracking()
                .Where(c => c.Web2Status == CampaignWeb2Status.PUBLISHED
                         && c.ModerationStatus != CampaignModerationStatus.BANNED
                         && c.ModerationStatus != CampaignModerationStatus.SUSPENDED)
                .GroupBy(c => c.Category)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToListAsync(ct).ConfigureAwait(false);
            return counts.ToDictionary(x => x.Key, x => x.Count);
        }

        public async Task<IReadOnlyDictionary<Guid, int>> GetChainIdsByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default)
        {
            var idList = ids.Distinct().ToList();
            if (idList.Count == 0) return new Dictionary<Guid, int>();
            var rows = await _context.Campaigns.AsNoTracking()
                .Where(c => idList.Contains(c.Id))
                .Select(c => new { c.Id, c.ChainId })
                .ToListAsync(ct).ConfigureAwait(false);
            return rows.ToDictionary(x => x.Id, x => x.ChainId);
        }

        public async Task AddAsync(Campaign campaign) =>
            await _context.Campaigns.AddAsync(campaign).ConfigureAwait(false);

        public void Update(Campaign campaign) =>
            _context.Campaigns.Update(campaign);

        public void Remove(Campaign campaign) =>
            _context.Campaigns.Remove(campaign);

        private static async Task<(IReadOnlyList<Campaign>, int)> PageAsync(
            IQueryable<Campaign> query, int page, int pageSize, CancellationToken ct)
        {
            var (p, size) = Paging.Normalize(page, pageSize);
            var total = await query.CountAsync(ct).ConfigureAwait(false);
            var items = await query.Skip((p - 1) * size).Take(size).ToListAsync(ct).ConfigureAwait(false);
            return (items, total);
        }
    }
}
