using Domain.Entities;
using Domain.Enums;
using Domain.ReadModels;

namespace Domain.Interfaces.Repositories
{
    public interface IModerationRepository
    {
        // Reports
        Task AddReportAsync(Report report);
        Task<IReadOnlyList<Report>> ListReportsByCampaignAndReporterAsync(Guid campaignId, string reporter, CancellationToken ct = default);
        /// <summary>True if this reporter already has an unresolved report (OPEN/REVIEWING) on the campaign —
        /// blocks a second concurrent report until an admin resolves or rejects the first.</summary>
        Task<bool> HasActiveReportByReporterAsync(Guid campaignId, string reporter, CancellationToken ct = default);
        /// <summary>Count of distinct reporters with an unresolved (OPEN/REVIEWING) report on the campaign —
        /// the numerator for the report auto-suspend threshold.</summary>
        Task<int> CountActiveReportersByCampaignAsync(Guid campaignId, CancellationToken ct = default);
        /// <summary>All reports for the given campaigns (newest first) — the creator's appeal context.
        /// Reporter identity is stripped downstream; the creator sees only the accusations.</summary>
        Task<IReadOnlyList<Report>> ListReportsByCampaignsAsync(IReadOnlyCollection<Guid> campaignIds, CancellationToken ct = default);
        /// <summary>Flat report list, optionally narrowed to one campaign and/or status.</summary>
        Task<(IReadOnlyList<Report> Items, int Total)> ListReportsAsync(ReportStatus? status, Guid? campaignId, int page, int pageSize, CancellationToken ct = default);
        /// <summary>Reports rolled up per campaign — the admin triage list. A campaign appears when it
        /// has at least one report matching <paramref name="status"/> (counts still cover all states).</summary>
        Task<(IReadOnlyList<ReportedCampaignSummary> Items, int Total)> ListReportedCampaignsAsync(ReportStatus? status, int page, int pageSize, CancellationToken ct = default);
        /// <summary>Tracked, still-actionable (OPEN/REVIEWING) reports of one campaign, for bulk status updates.</summary>
        Task<IReadOnlyList<Report>> ListActiveReportsForUpdateByCampaignAsync(Guid campaignId, CancellationToken ct = default);
        Task<Report?> GetReportByIdAsync(Guid id, CancellationToken ct = default);
        /// <summary>Tracked fetch for status mutations (no AsNoTracking, so SaveChanges persists).</summary>
        Task<Report?> GetReportForUpdateAsync(Guid id, CancellationToken ct = default);

        // Appeals
        Task AddAppealAsync(Appeal appeal);
        Task<bool> AppealExistsForCampaignAsync(Guid campaignId, CancellationToken ct = default);
        Task<(IReadOnlyList<Appeal> Items, int Total)> ListAppealsAsync(AppealStatus? status, int page, int pageSize, CancellationToken ct = default);
        Task<IReadOnlyList<Appeal>> ListAppealsByCreatorAsync(string creator, CancellationToken ct = default);
        /// <summary>Read-only fetch (incl. Campaign) of a single appeal for the admin detail view.</summary>
        Task<Appeal?> GetAppealByIdAsync(Guid id, CancellationToken ct = default);
        /// <summary>Tracked fetch (incl. Campaign) for resolving an appeal — SaveChanges persists the status change.</summary>
        Task<Appeal?> GetAppealForUpdateAsync(Guid id, CancellationToken ct = default);
    }
}
