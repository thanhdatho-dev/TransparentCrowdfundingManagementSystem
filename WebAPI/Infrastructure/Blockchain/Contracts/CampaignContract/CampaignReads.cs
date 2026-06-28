using System.Numerics;
using Nethereum.ABI.FunctionEncoding.Attributes;
using Nethereum.Contracts;

namespace Infrastructure.Blockchain.Contracts.CampaignContract
{
    // Typed view-call messages + output DTOs for the per-campaign clone's struct getters.

    [Function("getCampaignInfo", typeof(CampaignInfoOutputDTO))]
    public class GetCampaignInfoFunction : FunctionMessage { }

    [FunctionOutput]
    public class CampaignInfoOutputDTO : IFunctionOutputDTO
    {
        [Parameter("address", "factory", 1)] public string Factory { get; set; } = null!;
        [Parameter("address", "creator", 2)] public string Creator { get; set; } = null!;
        [Parameter("uint8", "state", 3)] public byte State { get; set; }
        [Parameter("uint256", "creatorFee", 4)] public BigInteger CreatorFee { get; set; }
        [Parameter("uint256", "fundingTarget", 5)] public BigInteger FundingTarget { get; set; }
        [Parameter("uint256", "fundedAmount", 6)] public BigInteger FundedAmount { get; set; }
        [Parameter("uint256", "spentAmount", 7)] public BigInteger SpentAmount { get; set; }
        [Parameter("uint256", "snapshot", 8)] public BigInteger Snapshot { get; set; }
        [Parameter("uint256", "startAt", 9)] public BigInteger StartAt { get; set; }
        [Parameter("uint256", "endAt", 10)] public BigInteger EndAt { get; set; }
        [Parameter("uint256", "spendingDeadline", 11)] public BigInteger SpendingDeadline { get; set; }
        [Parameter("uint256", "donorCount", 12)] public BigInteger DonorCount { get; set; }
        [Parameter("uint256", "proposalCount", 13)] public BigInteger ProposalCount { get; set; }
        [Parameter("uint256", "quorumPercent", 14)] public BigInteger QuorumPercent { get; set; }
    }

    [Function("getDonations", typeof(GetDonationsOutputDTO))]
    public class GetDonationsFunction : FunctionMessage { }

    [FunctionOutput]
    public class GetDonationsOutputDTO : IFunctionOutputDTO
    {
        [Parameter("tuple[]", "", 1)] public List<DonatingRecordStructDTO> Donations { get; set; } = [];
    }

    /// <summary>Mirror of the Solidity <c>ICampaign.DonatingRecord</c> struct (component order matters).</summary>
    public class DonatingRecordStructDTO
    {
        [Parameter("address", "donor", 1)] public string Donor { get; set; } = null!;
        [Parameter("uint256", "amount", 2)] public BigInteger Amount { get; set; }
        [Parameter("uint256", "donatedAt", 3)] public BigInteger DonatedAt { get; set; }
    }

    [Function("getProposals", typeof(GetProposalsOutputDTO))]
    public class GetProposalsFunction : FunctionMessage { }

    [FunctionOutput]
    public class GetProposalsOutputDTO : IFunctionOutputDTO
    {
        [Parameter("tuple[]", "", 1)] public List<ProposalStructDTO> Proposals { get; set; } = [];
    }

    /// <summary>Mirror of the Solidity <c>ICampaign.Proposal</c> struct (tuple component order matters).</summary>
    public class ProposalStructDTO
    {
        [Parameter("uint256", "id", 1)] public BigInteger Id { get; set; }
        [Parameter("uint256", "amount", 2)] public BigInteger Amount { get; set; }
        [Parameter("uint256", "forVotes", 3)] public BigInteger ForVotes { get; set; }
        [Parameter("uint256", "againstVotes", 4)] public BigInteger AgainstVotes { get; set; }
        [Parameter("uint256", "startAt", 5)] public BigInteger StartAt { get; set; }
        [Parameter("uint256", "endAt", 6)] public BigInteger EndAt { get; set; }
        [Parameter("bytes[]", "ipfsCID", 7)] public List<byte[]> IpfsCID { get; set; } = [];
        [Parameter("uint8", "state", 8)] public byte State { get; set; }
    }
}
