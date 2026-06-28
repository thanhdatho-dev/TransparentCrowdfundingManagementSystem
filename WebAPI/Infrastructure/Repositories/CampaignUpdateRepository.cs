using Domain.Entities;
using Domain.Interfaces.Repositories;
using Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class CampaignUpdateRepository(ApplicationDbContext context) : ICampaignUpdateRepository
    {
        private readonly ApplicationDbContext _context = context;

        public async Task AddAsync(CampaignUpdate update, CancellationToken ct = default) =>
            await _context.CampaignUpdates.AddAsync(update, ct).ConfigureAwait(false);

        public async Task<(IReadOnlyList<CampaignUpdate> Items, int Total)> ListByCampaignAsync(
            Guid campaignId, int page, int pageSize, CancellationToken ct = default)
        {
            var query = _context.CampaignUpdates.AsNoTracking()
                .Where(u => u.CampaignId == campaignId)
                .OrderByDescending(u => u.CreatedAt);

            var total = await query.CountAsync(ct).ConfigureAwait(false);
            var p = page < 1 ? 1 : page;
            var size = pageSize is < 1 or > 100 ? 20 : pageSize;
            var items = await query.Skip((p - 1) * size).Take(size).ToListAsync(ct).ConfigureAwait(false);
            return (items, total);
        }
    }
}
