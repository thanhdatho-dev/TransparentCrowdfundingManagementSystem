namespace API.Models.Requests.Campaigns
{
    public class LinkCampaignRequest
    {
        public Guid DraftId { get; set; }
        /// <summary>The chain the campaign was published on. Defaults to Sepolia for back-compat.</summary>
        public int ChainId { get; set; } = 11155111;
        /// <summary>The freshly-published on-chain clone address.</summary>
        public string CloneAddress { get; set; } = null!;
    }
}
