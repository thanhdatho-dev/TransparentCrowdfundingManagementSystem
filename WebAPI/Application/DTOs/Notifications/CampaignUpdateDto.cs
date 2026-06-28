namespace Application.DTOs.Notifications
{
    /// <summary>A creator-authored campaign activity/blog update.</summary>
    public class CampaignUpdateDto
    {
        public Guid Id { get; set; }
        public Guid CampaignId { get; set; }
        public string AuthorWallet { get; set; } = null!;
        public string Title { get; set; } = null!;
        public string Body { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
    }
}
