using Domain.Enums;

namespace Domain.ReadModels
{
    /// <summary>
    /// Aggregate row for the admin "reported campaigns" list: one campaign with the rolled-up
    /// counts of the reports filed against it. Lets the console show 50 complaints as a single
    /// triage row instead of 50 near-identical cards. Not an entity — a read-only projection.
    /// </summary>
    public sealed record ReportedCampaignSummary
    {
        public Guid CampaignId { get; init; }
        public string CampaignTitle { get; init; } = string.Empty;
        public string? CampaignAddress { get; init; }
        public CampaignModerationStatus ModerationStatus { get; init; }

        public int TotalReports { get; init; }
        public int OpenCount { get; init; }
        public int ReviewingCount { get; init; }
        public int ResolvedCount { get; init; }
        public int RejectedCount { get; init; }

        /// <summary>Distinct reporter wallets — a stronger abuse signal than raw count
        /// (20 reports from 20 donors ≠ 20 from one).</summary>
        public int DistinctReporters { get; init; }

        public DateTime LatestReportAt { get; init; }
    }
}
