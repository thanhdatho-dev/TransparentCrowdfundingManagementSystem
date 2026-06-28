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
