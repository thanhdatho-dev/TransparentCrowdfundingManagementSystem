namespace API.Models.Requests.Transactions
{
    public class TrackTransactionRequest
    {
        public string TxHash { get; set; } = null!;
        /// <summary>donate | publish | vote | execute | withdraw | createProposal | ...</summary>
        public string Type { get; set; } = null!;
        public string? CampaignAddress { get; set; }
    }
}
