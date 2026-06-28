using System.Numerics;

namespace Domain.Constants
{
    /// <summary>Mirror of the contracts' hard limits. 6-decimal USDT everywhere.</summary>
    public static class OnChainConstants
    {
        public const int UsdtDecimals = 6;
        public static readonly BigInteger OneUsdt = BigInteger.Pow(10, UsdtDecimals); // 1_000_000
        public static readonly BigInteger MinDonation = OneUsdt;                       // 1 USDT
        public static readonly BigInteger MinFundingTarget = 100 * OneUsdt;            // 100 USDT
        public const int DefaultQuorumPercent = 60;

        public const int SepoliaChainId = 11155111;
        public const int AmoyChainId = 80002;

        /// <summary>Chains a campaign may be published to (mirrors the backend Web3 config + the
        /// frontend SUPPORTED_CHAIN_IDS). Used to validate the creator's chosen donation network.</summary>
        public static readonly int[] SupportedChainIds = [SepoliaChainId, AmoyChainId];

        public static bool IsSupportedChain(int chainId) => Array.IndexOf(SupportedChainIds, chainId) >= 0;
    }
}
