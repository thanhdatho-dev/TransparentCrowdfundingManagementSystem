using System.Numerics;
using Application.Common;
using Domain.Constants;
using Domain.Enums;
using FluentAssertions;

namespace Application.Tests.Common
{
    /// <summary>Locks the off-chain mirror to the approved matrix — must stay in sync with the
    /// Solidity default table (CrowdFundingPlatform._defaultPolicy).</summary>
    public class WithdrawPolicyTableTests
    {
        private static BigInteger Usdt(long n) => n * OnChainConstants.OneUsdt;

        [Theory]
        [InlineData(9_999, WithdrawPolicyTable.Tier.Small)]
        [InlineData(10_000, WithdrawPolicyTable.Tier.Medium)]
        [InlineData(99_999, WithdrawPolicyTable.Tier.Medium)]
        [InlineData(100_000, WithdrawPolicyTable.Tier.Large)]
        public void TierFor_MapsFundingTargetToTier(long target, WithdrawPolicyTable.Tier expected)
        {
            WithdrawPolicyTable.TierFor(Usdt(target)).Should().Be(expected);
        }

        [Theory]
        // category, tier, min, first, max — a sample across the matrix (urgent front-loads, infra back-loads).
        [InlineData(CampaignCategory.DisasterRelief, WithdrawPolicyTable.Tier.Small, 5, 50, 40)]
        [InlineData(CampaignCategory.Medical, WithdrawPolicyTable.Tier.Small, 5, 40, 35)]
        [InlineData(CampaignCategory.Medical, WithdrawPolicyTable.Tier.Large, 2, 20, 20)]
        [InlineData(CampaignCategory.Education, WithdrawPolicyTable.Tier.Medium, 3, 20, 25)]
        [InlineData(CampaignCategory.Infrastructure, WithdrawPolicyTable.Tier.Small, 5, 15, 25)]
        [InlineData(CampaignCategory.Infrastructure, WithdrawPolicyTable.Tier.Large, 2, 10, 15)]
        [InlineData(CampaignCategory.Hardship, WithdrawPolicyTable.Tier.Large, 2, 20, 15)]
        public void DefaultPolicy_MatchesMatrix(CampaignCategory cat, WithdrawPolicyTable.Tier tier, int min, int first, int max)
        {
            var p = WithdrawPolicyTable.DefaultPolicy(cat, tier);
            (p.MinPct, p.FirstMaxPct, p.MaxPct).Should().Be((min, first, max));
        }

        [Fact]
        public void For_ResolvesTierFromTarget()
        {
            // DisasterRelief with a 5k target → Small tier → 5 / 50 / 40.
            var p = WithdrawPolicyTable.For(CampaignCategory.DisasterRelief, Usdt(5_000));
            (p.MinPct, p.FirstMaxPct, p.MaxPct).Should().Be((5, 50, 40));
        }
    }
}
