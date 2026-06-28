namespace Application.DTOs.Realtime
{
    /// <summary>Pushed when the on-chain campaign state changes (e.g. FUNDING→ACTIVE, →SUSPENDED).</summary>
    public class CampaignStateUpdate
    {
        public string Address { get; set; } = null!;
        public string State { get; set; } = null!;
        public string FundedAmount { get; set; } = "0";
        // Included so a client listening only to StateUpdated can recompute the funding bar.
        public string FundingTarget { get; set; } = "0";
        public double ProgressPercent { get; set; }
    }
}
