namespace Application.DTOs.ModerationDTOs
{
    /// <summary>A creator's appeal against a reported campaign, with the campaign's appeal deadline.</summary>
    public class AppealDto
    {
        public Guid Id { get; set; }
        public Guid CampaignId { get; set; }
        public string? CampaignAddress { get; set; }
        public string? CampaignTitle { get; set; }
        public string CreatorWalletAddress { get; set; } = null!;
        public string Content { get; set; } = null!;
        /// <summary>Supporting-document URLs/CIDs submitted as evidence.</summary>
        public List<string> Documents { get; set; } = [];
        public string Status { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public DateTime? AppealDeadline { get; set; }
    }
}
