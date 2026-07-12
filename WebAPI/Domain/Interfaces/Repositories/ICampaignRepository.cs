using Domain.Entities;
using Domain.Enums;

namespace Domain.Interfaces.Repositories
{
    public interface ICampaignRepository
    {
        Task<Campaign?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<Campaign?> GetByIdWithImagesAsync(Guid id, CancellationToken ct = default);

        /// <summary>Lookup by the on-chain clone address (case-insensitive).</summary>
        Task<Campaign?> GetByAddressAsync(string onChainAddress, CancellationToken ct = default);

        /// <summary>Detail lookup by clone address, including images.</summary>
        Task<Campaign?> GetDetailByAddressAsync(string onChainAddress, CancellationToken ct = default);

        /// <summary>Publicly listable campaigns (PUBLISHED, not banned), filtered + paged.</summary>
        Task<(IReadOnlyList<Campaign> Items, int Total)> ListPublishedAsync(
            CampaignListFilter filter, CancellationToken ct = default);

        /// <summary>All of a creator's campaigns across every status (owner view, for /campaigns/mine).</summary>
        Task<(IReadOnlyList<Campaign> Items, int Total)> ListByCreatorAsync(string creator, int page, int pageSize, CancellationToken ct = default);

        /// <summary>A creator's publicly-visible campaigns only (PUBLISHED + not banned) — for the
        /// public profile (/users/:address/campaigns). Excludes drafts/pending/rejected.</summary>
        Task<(IReadOnlyList<Campaign> Items, int Total)> ListPublishedByCreatorAsync(string creator, int page, int pageSize, CancellationToken ct = default);

        /// <summary>Campaigns in the moderation/review pipeline, filtered by web2 status and paged.
        /// A null status spans all review states (PENDING, VERIFIED, REJECTED); DRAFT and PUBLISHED
        /// are never returned here. <paramref name="newestFirst"/> orders by submission time
        /// (newest first by default; false = oldest first).</summary>
        Task<(IReadOnlyList<Campaign> Items, int Total)> ListForReviewAsync(
            CampaignWeb2Status? status, int page, int pageSize, bool newestFirst = true, CancellationToken ct = default);

        /// <summary>A creator's campaigns they may currently appeal: UNDER_APPEAL (the admin's 24h
        /// window) or SUSPENDED (a reversible web2 hide the creator can contest to get lifted). For the
        /// creator's appeal page.</summary>
        Task<IReadOnlyList<Campaign>> ListByCreatorAppealableAsync(string creator, CancellationToken ct = default);

        /// <summary>Per-category counts of publicly listable campaigns (for /categories).</summary>
        Task<IReadOnlyDictionary<CampaignCategory, int>> ListedCategoryCountsAsync(CancellationToken ct = default);

        /// <summary>Map a set of campaign ids to their on-chain ChainId, for enriching cross-campaign
        /// activity lists (a user's donations/votes span campaigns on different chains).</summary>
        Task<IReadOnlyDictionary<Guid, int>> GetChainIdsByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default);

        Task AddAsync(Campaign campaign);
        void Update(Campaign campaign);

        /// <summary>Remove a campaign (cascades to images/donations/proposals). Only valid for
        /// off-chain drafts — callers must enforce <see cref="Campaign.EnsureDeletable"/>.</summary>
        void Remove(Campaign campaign);
    }
}
