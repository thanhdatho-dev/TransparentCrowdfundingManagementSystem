using System.Numerics;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;

namespace Application.Tests.TestHelpers
{
    /// <summary>Builds <see cref="Campaign"/> fixtures in known lifecycle states for handler tests.</summary>
    internal static class CampaignBuilder
    {
        public const string Creator = "0x1111111111111111111111111111111111111111";
        public const string Clone = "0x2222222222222222222222222222222222222222";
        public const string Donor = "0x3333333333333333333333333333333333333333";
        public static readonly BigInteger Target = 1000 * OnChainConstants.OneUsdt;

        public static Campaign Draft(string? creator = null, BigInteger? target = null)
        {
            var c = Campaign.CreateDraft(
                creator ?? Creator, "Title", "Story", CampaignCategory.Medical,
                target ?? Target, DateTime.UtcNow.AddDays(30), OnChainConstants.SepoliaChainId);
            c.Id = Guid.NewGuid();
            return c;
        }

        public static Campaign Verified(string? creator = null, BigInteger? target = null)
        {
            var c = Draft(creator, target);
            c.Submit();
            c.Approve("admin");
            return c;
        }

        public static Campaign Published(string? creator = null, string? clone = null, BigInteger? target = null)
        {
            var c = Verified(creator, target);
            c.LinkOnChain(11155111, clone ?? Clone, c.FundingTarget, OnChainConstants.DefaultQuorumPercent,
                DateTime.UtcNow, DateTime.UtcNow.AddDays(30));
            return c;
        }

        /// <summary>Published + funded to target and moved to on-chain ACTIVE (target reached), so
        /// proposal/vote/execute prepare-checks pass. FundedAmount defaults to the funding target.</summary>
        public static Campaign Active(string? creator = null, string? clone = null, BigInteger? target = null, BigInteger? funded = null)
        {
            var c = Published(creator, clone, target);
            c.IndexStateChange(CampaignState.ACTIVE, funded ?? c.FundingTarget, DateTime.UtcNow, 1);
            return c;
        }
    }
}
