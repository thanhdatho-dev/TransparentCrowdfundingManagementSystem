using System.Numerics;
using Nethereum.ABI.FunctionEncoding.Attributes;
using Nethereum.Contracts;

namespace Infrastructure.Blockchain.Contracts.PlatformContract
{
    // Typed contract messages for the CrowdFundingPlatform factory.

    [Function("publishCampaign", "address")]
    public class PublishCampaignFunction : FunctionMessage
    {
        [Parameter("uint256", "fundingTarget", 1)] public BigInteger FundingTarget { get; set; }
        [Parameter("uint256", "endAt", 2)] public BigInteger EndAt { get; set; }
        [Parameter("uint8", "category", 3)] public byte Category { get; set; }
    }

    [Function("banCampaign")]
    public class BanCampaignFunction : FunctionMessage
    {
        [Parameter("address", "campaign", 1)] public string Campaign { get; set; } = null!;
    }

    [Function("pause")]
    public class PauseFunction : FunctionMessage { }

    [Function("unpause")]
    public class UnpauseFunction : FunctionMessage { }

    [Function("getCampaignCount", "uint256")]
    public class GetCampaignCountFunction : FunctionMessage { }

    [Function("isCampaign", "bool")]
    public class IsCampaignFunction : FunctionMessage
    {
        [Parameter("address", "campaign", 1)] public string Campaign { get; set; } = null!;
    }

    // Ownable2Step current owner — the deployer until ownership is transferred. Used to elevate
    // the platform owner's wallet to Admin on SIWE sign-in.
    [Function("owner", "address")]
    public class OwnerFunction : FunctionMessage { }
}
