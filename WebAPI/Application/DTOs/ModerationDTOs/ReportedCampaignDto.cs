namespace Application.DTOs.ModerationDTOs
{
    /// <summary>A campaign with its reports rolled up — one triage row for the admin console.</summary>
    public class ReportedCampaignDto
    {
        public Guid CampaignId { get; set; }
        public string? CampaignAddress { get; set; }
        public string CampaignTitle { get; set; } = null!;
        public string ModerationStatus { get; set; } = null!;

        public int TotalReports { get; set; }
        public int OpenCount { get; set; }
        public int ReviewingCount { get; set; }
        public int ResolvedCount { get; set; }
        public int RejectedCount { get; set; }
        public int DistinctReporters { get; set; }

        public DateTime LatestReportAt { get; set; }
    }
}
