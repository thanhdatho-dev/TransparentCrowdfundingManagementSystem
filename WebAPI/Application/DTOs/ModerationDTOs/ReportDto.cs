namespace Application.DTOs.ModerationDTOs
{
    /// <summary>A donor's report against a campaign.</summary>
    public class ReportDto
    {
        public Guid Id { get; set; }
        public Guid CampaignId { get; set; }
        public string? CampaignAddress { get; set; }
        public string ReporterWalletAddress { get; set; } = null!;
        public string Reason { get; set; } = null!;
        public string Status { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
    }
}
