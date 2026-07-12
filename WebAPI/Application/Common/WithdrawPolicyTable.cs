using System.Numerics;
using Domain.Enums;

namespace Application.Common
{
    /// <summary>
    /// Off-chain mirror of the on-chain default withdraw-policy matrix (see CrowdFundingPlatform
    /// `_defaultPolicy` / `_tierFor`). Per-proposal spend bounds vary by charity category and fund
    /// size: urgent categories front-load the first tranche, infrastructure/education back-load it,
    /// and every category shrinks as the fund grows (proportionate oversight).
    ///
    /// This mirrors the DEFAULTS; an owner override applied on-chain (setWithdrawPolicy) is not
    /// reflected here — the contract remains the authoritative guard, this only powers the UX/pre-check
    /// so a valid-looking amount doesn't reach the wallet and revert.
    /// </summary>
    public static class WithdrawPolicyTable
    {
        public readonly record struct Policy(int MinPct, int FirstMaxPct, int MaxPct);

        // Fund-size tiers by funding target (6-decimal USDT): Small < 10k, Medium < 100k, else Large.
        private static readonly BigInteger TierSmallMax = 10_000 * OneUsdt;
        private static readonly BigInteger TierMediumMax = 100_000 * OneUsdt;
        private static BigInteger OneUsdt => BigInteger.Pow(10, 6);

        public enum Tier { Small = 0, Medium = 1, Large = 2 }

        public static Tier TierFor(BigInteger fundingTarget) =>
            fundingTarget < TierSmallMax ? Tier.Small
            : fundingTarget < TierMediumMax ? Tier.Medium
            : Tier.Large;

        /// <summary>The default policy for a (category, tier). Mirrors the Solidity default table.</summary>
        public static Policy DefaultPolicy(CampaignCategory category, Tier tier)
        {
            // Min floor per size tier (anti-dust): Small 5% · Medium 3% · Large 2%.
            var min = tier == Tier.Small ? 5 : tier == Tier.Medium ? 3 : 2;

            // firstMax / subsequentMax per (category, tier).
            (int first, int max) = category switch
            {
                CampaignCategory.Medical => tier switch
                {
                    Tier.Small => (40, 35),
                    Tier.Medium => (30, 25),
                    _ => (20, 20),
                },
                CampaignCategory.Education => tier switch
                {
                    Tier.Small => (25, 30),
                    Tier.Medium => (20, 25),
                    _ => (15, 20),
                },
                CampaignCategory.DisasterRelief => tier switch
                {
                    Tier.Small => (50, 40),
                    Tier.Medium => (35, 30),
                    _ => (25, 20),
                },
                CampaignCategory.Infrastructure => tier switch
                {
                    Tier.Small => (15, 25),
                    Tier.Medium => (12, 20),
                    _ => (10, 15),
                },
                _ => tier switch // Hardship
                {
                    Tier.Small => (30, 30),
                    Tier.Medium => (25, 25),
                    _ => (20, 15),
                },
            };
            return new Policy(min, first, max);
        }

        /// <summary>Resolve the default policy from a category and funding target in one step.</summary>
        public static Policy For(CampaignCategory category, BigInteger fundingTarget) =>
            DefaultPolicy(category, TierFor(fundingTarget));
    }
}
