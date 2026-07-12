using System.Numerics;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class DonationRepository(ApplicationDbContext context) : IDonationRepository
    {
        private readonly ApplicationDbContext _context = context;

        public async Task<(IReadOnlyList<Donation> Items, int Total)> ListByCampaignAsync(
            Guid campaignId, int page, int pageSize, CancellationToken ct = default)
        {
            var query = _context.Donations.AsNoTracking().Where(d => d.CampaignId == campaignId);
            return await PageAsync(query.OrderByDescending(d => d.DonatedAt), page, pageSize, ct).ConfigureAwait(false);
        }

        public Task<Donation?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            _context.Donations.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id, ct);

        public async Task<(IReadOnlyList<Donation> Items, int Total)> ListByDonorAsync(
            string donor, int page, int pageSize, CancellationToken ct = default)
        {
            var addr = donor.ToLowerInvariant();
            var query = _context.Donations.AsNoTracking().Where(d => d.DonorWalletAddress == addr);
            return await PageAsync(query.OrderByDescending(d => d.DonatedAt), page, pageSize, ct).ConfigureAwait(false);
        }

        public Task<bool> ExistsByTxAsync(Guid campaignId, string txHash, int logIndex, CancellationToken ct = default) =>
            _context.Donations.AnyAsync(d => d.CampaignId == campaignId && d.TxHash == txHash && d.LogIndex == logIndex, ct);

        public async Task AddAsync(Donation donation, CancellationToken ct = default) =>
            await _context.Donations.AddAsync(donation, ct).ConfigureAwait(false);

        public async Task<BigInteger> SumByCampaignAndDonorAsync(Guid campaignId, string donor, CancellationToken ct = default)
        {
            var addr = donor.ToLowerInvariant();
            // BigInteger can't be summed in SQL → pull the (converted) amounts and fold in memory.
            var amounts = await _context.Donations.AsNoTracking()
                .Where(d => d.CampaignId == campaignId && d.DonorWalletAddress == addr)
                .Select(d => d.Amount)
                .ToListAsync(ct).ConfigureAwait(false);
            return amounts.Aggregate(BigInteger.Zero, (a, b) => a + b);
        }

        public Task<int> CountDistinctCampaignsByDonorAsync(string donor, CancellationToken ct = default)
        {
            var addr = donor.ToLowerInvariant();
            return _context.Donations.AsNoTracking()
                .Where(d => d.DonorWalletAddress == addr)
                .Select(d => d.CampaignId)
                .Distinct()
                .CountAsync(ct);
        }

        public Task<int> CountDistinctDonorsByCampaignAsync(Guid campaignId, CancellationToken ct = default) =>
            _context.Donations.AsNoTracking()
                .Where(d => d.CampaignId == campaignId)
                .Select(d => d.DonorWalletAddress)
                .Distinct()
                .CountAsync(ct);

        public async Task<BigInteger> TotalDonatedByAsync(string donor, CancellationToken ct = default)
        {
            var addr = donor.ToLowerInvariant();
            // BigInteger can't be summed in SQL → pull the (converted) amounts and fold in memory.
            var amounts = await _context.Donations.AsNoTracking()
                .Where(d => d.DonorWalletAddress == addr)
                .Select(d => d.Amount)
                .ToListAsync(ct).ConfigureAwait(false);
            return amounts.Aggregate(BigInteger.Zero, (a, b) => a + b);
        }

        private static async Task<(IReadOnlyList<Donation>, int)> PageAsync(
            IQueryable<Donation> query, int page, int pageSize, CancellationToken ct)
        {
            var (p, size) = Paging.Normalize(page, pageSize);
            var total = await query.CountAsync(ct).ConfigureAwait(false);
            var items = await query.Skip((p - 1) * size).Take(size).ToListAsync(ct).ConfigureAwait(false);
            return (items, total);
        }
    }
}
