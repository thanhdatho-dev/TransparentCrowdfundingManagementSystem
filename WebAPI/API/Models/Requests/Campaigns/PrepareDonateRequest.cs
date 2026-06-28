namespace API.Models.Requests.Campaigns
{
    public class PrepareDonateRequest
    {
        /// <summary>Donation amount in 6-decimal base units (e.g. "5000000" = 5 USDT).</summary>
        public string Amount { get; set; } = null!;
    }
}
