using System.Numerics;
using Domain.Entities;

namespace Domain.Interfaces.Repositories
{
    public interface IDonationRepository
    {
        Task<(IReadOnlyList<Donation> Items, int Total)> ListByCampaignAsync(Guid campaignId, int page, int pageSize, CancellationToken ct = default);
        Task<Donation?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<(IReadOnlyList<Donation> Items, int Total)> ListByDonorAsync(string donor, int page, int pageSize, CancellationToken ct = default);

        // Immediate (post-confirm) indexing
        /// <summary>True if a donation row already exists for this exact event (campaign, tx, log index).</summary>
        Task<bool> ExistsByTxAsync(Guid campaignId, string txHash, int logIndex, CancellationToken ct = default);
        Task AddAsync(Donation donation, CancellationToken ct = default);
        /// <summary>Sum of a donor's donations to one campaign — the on-chain vote weight (frozen at activation).</summary>
        Task<BigInteger> SumByCampaignAndDonorAsync(Guid campaignId, string donor, CancellationToken ct = default);
        /// <summary>Number of distinct donors of a campaign — the denominator for the report auto-suspend threshold.</summary>
        Task<int> CountDistinctDonorsByCampaignAsync(Guid campaignId, CancellationToken ct = default);

        // Account stats
        Task<int> CountDistinctCampaignsByDonorAsync(string donor, CancellationToken ct = default);
        Task<BigInteger> TotalDonatedByAsync(string donor, CancellationToken ct = default);
    }
}
