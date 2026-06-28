namespace API.Models.Requests.Campaigns
{
    public class PrepareCreateProposalRequest
    {
        public List<string> IpfsCids { get; set; } = [];
        /// <summary>Requested spend in USDT base units (6-decimal), as a string.</summary>
        public string Amount { get; set; } = null!;
        public DateTime EndAt { get; set; }
    }
}
