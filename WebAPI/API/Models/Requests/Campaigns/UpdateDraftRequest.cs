namespace API.Models.Requests.Campaigns
{
    /// <summary>All fields optional; nulls leave the existing value unchanged.</summary>
    public class UpdateDraftRequest
    {
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? Category { get; set; }
        public string? FundingTarget { get; set; }
        public DateTime? EndAt { get; set; }
        public List<string>? ImageUrls { get; set; }
        /// <summary>Change the donation network while still a draft. Null leaves it unchanged.</summary>
        public int? ChainId { get; set; }
    }
}
