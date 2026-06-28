using System.Numerics;
using Domain.Entities;

namespace Domain.Interfaces.Repositories
{
    public interface IDonationRepository
    {
        Task<(IReadOnlyList<Donation> Items, int Total)> ListByCampaignAsync(Guid campaignId, int page, int pageSize, CancellationToken ct = default);
        Task<Donation?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<(IReadOnlyList<Donation> Items, int Total)> ListByDonorAsync(string donor, int page, int pageSize, CancellationToken ct = default);

        // Account stats
        Task<int> CountDistinctCampaignsByDonorAsync(string donor, CancellationToken ct = default);
        Task<BigInteger> TotalDonatedByAsync(string donor, CancellationToken ct = default);
    }
}
