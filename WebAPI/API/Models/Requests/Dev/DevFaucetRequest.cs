namespace API.Models.Requests.Dev
{
    /// <summary>Dev faucet: mint MockUSDT to a wallet so it can donate.</summary>
    public class DevFaucetRequest
    {
        public string Wallet { get; set; } = null!;
        /// <summary>Chain to mint on. Defaults to Sepolia.</summary>
        public int ChainId { get; set; } = 11155111;
        /// <summary>Whole USDT to mint (not base units). Defaults to 10,000.</summary>
        public int? AmountUsdt { get; set; }
    }
}
