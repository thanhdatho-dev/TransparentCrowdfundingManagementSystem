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
    }

    [Event("CampaignSuspendedByPlatform")]
    public class CampaignSuspendedByPlatformEventDTO : IEventDTO
    {
        [Parameter("address", "campaign", 1, true)] public string Campaign { get; set; } = null!;
        [Parameter("address", "owner", 2, true)] public string Owner { get; set; } = null!;
    }
}
