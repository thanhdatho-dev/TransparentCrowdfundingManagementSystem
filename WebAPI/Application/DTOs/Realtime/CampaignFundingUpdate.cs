namespace Application.DTOs.Realtime
{
    /// <summary>Pushed when a donation moves the funding bar (or the campaign auto-activates).</summary>
    public class CampaignFundingUpdate
    {
        public string Address { get; set; } = null!;
        public string FundedAmount { get; set; } = "0";
        public string FundingTarget { get; set; } = "0";
        public string SpentAmount { get; set; } = "0";
        public double ProgressPercent { get; set; }
        public int DonorCount { get; set; }
        public string State { get; set; } = null!;
    }
}
