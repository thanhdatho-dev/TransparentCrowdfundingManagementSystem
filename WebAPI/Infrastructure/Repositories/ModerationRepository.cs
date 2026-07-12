using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.ReadModels;
using Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class ModerationRepository(ApplicationDbContext context) : IModerationRepository
    {
        private readonly ApplicationDbContext _context = context;

        // ---- Reports ----
        public async Task AddReportAsync(Report report) =>
            await _context.Reports.AddAsync(report).ConfigureAwait(false);

        public async Task<IReadOnlyList<Report>> ListReportsByCampaignAndReporterAsync(
            Guid campaignId, string reporter, CancellationToken ct = default)
        {
            var addr = reporter.ToLowerInvariant();
            return await _context.Reports.AsNoTracking()
                .Where(r => r.CampaignId == campaignId && r.ReporterWalletAddress == addr)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(ct).ConfigureAwait(false);
        }

        public async Task<bool> HasActiveReportByReporterAsync(
            Guid campaignId, string reporter, CancellationToken ct = default)
        {
            var addr = reporter.ToLowerInvariant();
            return await _context.Reports.AsNoTracking()
                .AnyAsync(r => r.CampaignId == campaignId && r.ReporterWalletAddress == addr
                    && (r.Status == ReportStatus.OPEN || r.Status == ReportStatus.REVIEWING), ct)
                .ConfigureAwait(false);
        }

        public Task<int> CountActiveReportersByCampaignAsync(Guid campaignId, CancellationToken ct = default) =>
            _context.Reports.AsNoTracking()
                .Where(r => r.CampaignId == campaignId
                    && (r.Status == ReportStatus.OPEN || r.Status == ReportStatus.REVIEWING))
                .Select(r => r.ReporterWalletAddress)
                .Distinct()
                .CountAsync(ct);

        public async Task<IReadOnlyList<Report>> ListReportsByCampaignsAsync(
            IReadOnlyCollection<Guid> campaignIds, CancellationToken ct = default)
        {
            if (campaignIds.Count == 0) return [];
            return await _context.Reports.AsNoTracking()
                .Where(r => campaignIds.Contains(r.CampaignId))
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(ct).ConfigureAwait(false);
        }

        public async Task<(IReadOnlyList<Report> Items, int Total)> ListReportsAsync(
            ReportStatus? status, Guid? campaignId, int page, int pageSize, CancellationToken ct = default)
        {
            var query = _context.Reports.AsNoTracking().Include(r => r.Campaign).AsQueryable();
            if (campaignId is { } cid) query = query.Where(r => r.CampaignId == cid);
            if (status is { } s) query = query.Where(r => r.Status == s);
            var ordered = query.OrderByDescending(r => r.CreatedAt);

            var (p, size) = Paging.Normalize(page, pageSize);
            var total = await ordered.CountAsync(ct).ConfigureAwait(false);
            var items = await ordered.Skip((p - 1) * size).Take(size).ToListAsync(ct).ConfigureAwait(false);
            return (items, total);
        }

        public async Task<(IReadOnlyList<ReportedCampaignSummary> Items, int Total)> ListReportedCampaignsAsync(
            ReportStatus? status, int page, int pageSize, CancellationToken ct = default)
        {
            // A status filter selects which campaigns surface (those owning ≥1 report in that
            // status), but the per-campaign counts always reflect the full breakdown so the admin
            // sees the whole picture for a campaign once it's in view.
            var matchingCampaignIds = _context.Reports.AsNoTracking()
                .Where(r => status == null || r.Status == status)
                .Select(r => r.CampaignId)
                .Distinct();

            var grouped = _context.Reports.AsNoTracking()
                .Where(r => matchingCampaignIds.Contains(r.CampaignId))
                .GroupBy(r => new { r.CampaignId, r.Campaign!.Title, r.Campaign!.OnChainAddress, r.Campaign!.ModerationStatus })
                .Select(g => new
                {
                    g.Key.CampaignId,
                    g.Key.Title,
                    g.Key.OnChainAddress,
                    g.Key.ModerationStatus,
                    Total = g.Count(),
                    Open = g.Count(r => r.Status == ReportStatus.OPEN),
                    Reviewing = g.Count(r => r.Status == ReportStatus.REVIEWING),
                    Resolved = g.Count(r => r.Status == ReportStatus.RESOLVED),
                    Rejected = g.Count(r => r.Status == ReportStatus.REJECTED),
                    Latest = g.Max(r => r.CreatedAt)
                })
                // Campaigns needing attention float up: most unhandled first, then most recent.
                .OrderByDescending(x => x.Open)
                .ThenByDescending(x => x.Latest);

            var (p, size) = Paging.Normalize(page, pageSize);
            var total = await grouped.CountAsync(ct).ConfigureAwait(false);
            var rows = await grouped.Skip((p - 1) * size).Take(size).ToListAsync(ct).ConfigureAwait(false);

            // Distinct reporter counts for just this page. Computed from DISTINCT (campaign, reporter)
            // pairs rather than COUNT(DISTINCT)-in-GROUP-BY, which not every provider translates.
            var ids = rows.Select(r => r.CampaignId).ToList();
            var pairs = await _context.Reports.AsNoTracking()
                .Where(r => ids.Contains(r.CampaignId))
                .Select(r => new { r.CampaignId, r.ReporterWalletAddress })
                .Distinct()
                .ToListAsync(ct).ConfigureAwait(false);
            var distinctReporters = pairs
                .GroupBy(x => x.CampaignId)
                .ToDictionary(g => g.Key, g => g.Count());

            var items = rows.Select(r => new ReportedCampaignSummary
            {
                CampaignId = r.CampaignId,
                CampaignTitle = r.Title,
                CampaignAddress = r.OnChainAddress,
                ModerationStatus = r.ModerationStatus,
                TotalReports = r.Total,
                OpenCount = r.Open,
                ReviewingCount = r.Reviewing,
                ResolvedCount = r.Resolved,
                RejectedCount = r.Rejected,
                DistinctReporters = distinctReporters.TryGetValue(r.CampaignId, out var d) ? d : 0,
                LatestReportAt = r.Latest
            }).ToList();

            return (items, total);
        }

        public async Task<IReadOnlyList<Report>> ListActiveReportsForUpdateByCampaignAsync(
            Guid campaignId, CancellationToken ct = default) =>
            // Tracked (no AsNoTracking) so the bulk handler's SaveChanges persists each UpdateStatus.
            await _context.Reports.Include(r => r.Campaign)
                .Where(r => r.CampaignId == campaignId
                         && (r.Status == ReportStatus.OPEN || r.Status == ReportStatus.REVIEWING))
                .ToListAsync(ct).ConfigureAwait(false);

        public Task<Report?> GetReportByIdAsync(Guid id, CancellationToken ct = default) =>
            _context.Reports.AsNoTracking().Include(r => r.Campaign).FirstOrDefaultAsync(r => r.Id == id, ct);

        public Task<Report?> GetReportForUpdateAsync(Guid id, CancellationToken ct = default) =>
            _context.Reports.FirstOrDefaultAsync(r => r.Id == id, ct);

        // ---- Appeals ----
        public async Task AddAppealAsync(Appeal appeal) =>
            await _context.Appeals.AddAsync(appeal).ConfigureAwait(false);

        public Task<bool> AppealExistsForCampaignAsync(Guid campaignId, CancellationToken ct = default) =>
            _context.Appeals.AsNoTracking()
                .AnyAsync(a => a.CampaignId == campaignId && a.Status == AppealStatus.SUBMITTED, ct);

        public async Task<(IReadOnlyList<Appeal> Items, int Total)> ListAppealsAsync(
            AppealStatus? status, int page, int pageSize, CancellationToken ct = default)
        {
            var query = _context.Appeals.AsNoTracking().Include(a => a.Campaign).AsQueryable();
            if (status is { } s) query = query.Where(a => a.Status == s);
            var ordered = query.OrderByDescending(a => a.CreatedAt);

            var (p, size) = Paging.Normalize(page, pageSize);
            var total = await ordered.CountAsync(ct).ConfigureAwait(false);
            var items = await ordered.Skip((p - 1) * size).Take(size).ToListAsync(ct).ConfigureAwait(false);
            return (items, total);
        }

        public async Task<IReadOnlyList<Appeal>> ListAppealsByCreatorAsync(string creator, CancellationToken ct = default)
        {
            var addr = creator.ToLowerInvariant();
            return await _context.Appeals.AsNoTracking().Include(a => a.Campaign)
                .Where(a => a.CreatorWalletAddress == addr)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync(ct).ConfigureAwait(false);
        }

        public Task<Appeal?> GetAppealByIdAsync(Guid id, CancellationToken ct = default) =>
            _context.Appeals.AsNoTracking().Include(a => a.Campaign).FirstOrDefaultAsync(a => a.Id == id, ct);

        public Task<Appeal?> GetAppealForUpdateAsync(Guid id, CancellationToken ct = default) =>
            // Tracked (no AsNoTracking) so the resolve handler's SaveChanges persists the status change.
            _context.Appeals.Include(a => a.Campaign).FirstOrDefaultAsync(a => a.Id == id, ct);
    }
}
