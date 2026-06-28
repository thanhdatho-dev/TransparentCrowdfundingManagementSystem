using System.Numerics;
using Nethereum.ABI.FunctionEncoding.Attributes;
using Nethereum.Contracts;

namespace Infrastructure.Blockchain.Contracts.CampaignContract
{
    // Typed contract messages for the per-campaign clone.

    [Function("donate")]
    public class DonateFunction : FunctionMessage
    {
        [Parameter("uint256", "amount", 1)] public BigInteger Amount { get; set; }
    }

    [Function("withdraw")]
    public class WithdrawFunction : FunctionMessage { }

    [Function("withdrawCreatorFee")]
    public class WithdrawCreatorFeeFunction : FunctionMessage { }

    [Function("createProposal")]
    public class CreateProposalFunction : FunctionMessage
    {
        [Parameter("bytes[]", "ipfsCID", 1)] public List<byte[]> IpfsCID { get; set; } = [];
        [Parameter("uint256", "amount", 2)] public BigInteger Amount { get; set; }
        [Parameter("uint256", "endAt", 3)] public BigInteger EndAt { get; set; }
    }

    [Function("castVote")]
    public class CastVoteFunction : FunctionMessage
    {
        [Parameter("bool", "isFor", 1)] public bool IsFor { get; set; }
    }

    [Function("executeProposal")]
    public class ExecuteProposalFunction : FunctionMessage { }

    [Function("syncState")]
    public class SyncStateFunction : FunctionMessage { }

    /// <summary>Reads the public <c>state</c> var (CampaignState ordinal).</summary>
    [Function("state", "uint8")]
    public class StateFunction : FunctionMessage { }

    [Function("isDonor", "bool")]
    public class IsDonorFunction : FunctionMessage
    {
        [Parameter("address", "account", 1)] public string Account { get; set; } = null!;
    }
}
