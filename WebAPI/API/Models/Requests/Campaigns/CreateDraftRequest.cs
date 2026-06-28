namespace API.Models.Requests.Campaigns
{
    public class CreateDraftRequest
    {
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string Category { get; set; } = null!;
        /// <summary>Funding target in USDT base units (6-decimal), as a string to avoid JS precision loss.</summary>
        public string FundingTarget { get; set; } = null!;
        public DateTime EndAt { get; set; }
        public List<string> ImageUrls { get; set; } = [];
        /// <summary>The chain (network) the campaign will accept donations on once published.</summary>
        public int ChainId { get; set; }
    }
}
