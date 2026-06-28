using Domain.Entities;

namespace Domain.Interfaces.Repositories
{
    public interface ICampaignUpdateRepository
    {
        Task AddAsync(CampaignUpdate update, CancellationToken ct = default);
        Task<(IReadOnlyList<CampaignUpdate> Items, int Total)> ListByCampaignAsync(
            Guid campaignId, int page, int pageSize, CancellationToken ct = default);
    }
}
