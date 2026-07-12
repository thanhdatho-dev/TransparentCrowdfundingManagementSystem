using System.Numerics;
using Nethereum.ABI.FunctionEncoding.Attributes;
using Nethereum.Contracts;

namespace Infrastructure.Blockchain.Contracts.PlatformContract
{
    [Event("CampaignPublished")]
    public class CampaignPublishedEventDTO : IEventDTO
    {
        [Parameter("address", "campaign", 1, true)] public string Campaign { get; set; } = null!;
        [Parameter("address", "creator", 2, true)] public string Creator { get; set; } = null!;
        [Parameter("uint256", "fundingTarget", 3, false)] public BigInteger FundingTarget { get; set; }
        /// <summary>Creator-declared charity category (0-4). The indexer cross-checks it against the
        /// admin-approved category to catch a creator publishing under a more lenient policy.</summary>
        [Parameter("uint8", "category", 4, false)] public byte Category { get; set; }
    }

    [Event("CampaignSuspendedByPlatform")]
    public class CampaignSuspendedByPlatformEventDTO : IEventDTO
    {
        [Parameter("address", "campaign", 1, true)] public string Campaign { get; set; } = null!;
        [Parameter("address", "owner", 2, true)] public string Owner { get; set; } = null!;
    }
}
