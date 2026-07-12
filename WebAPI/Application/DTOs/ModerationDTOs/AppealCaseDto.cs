namespace Application.DTOs.ModerationDTOs
{
    /// <summary>One row on the creator's appeal page: a campaign currently open for appeal
    /// (or with a past appeal), plus whether the creator may still submit and any existing appeal.</summary>
    public class AppealCaseDto
    {
        public Guid CampaignId { get; set; }
        public string CampaignTitle { get; set; } = null!;
        public string? CampaignAddress { get; set; }
        public string ModerationStatus { get; set; } = null!;
        public DateTime? AppealDeadline { get; set; }
        /// <summary>True while the window is UNDER_APPEAL, not past the deadline, and no appeal is pending.</summary>
        public bool CanAppeal { get; set; }
        /// <summary>The submitted appeal, if one exists yet.</summary>
        public AppealDto? Appeal { get; set; }

        /// <summary>The donor reports that put this campaign under moderation — the accusations the
        /// creator is defending against. Reporter identity is omitted; newest first.</summary>
        public IReadOnlyList<ReportReasonDto> Reports { get; set; } = [];
    }
}
