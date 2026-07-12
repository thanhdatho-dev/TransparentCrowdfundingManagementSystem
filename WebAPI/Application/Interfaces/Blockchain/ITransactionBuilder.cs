using System.Numerics;
using Application.DTOs.Blockchain;

namespace Application.Interfaces.Blockchain
{
    /// <summary>Encodes calldata into unsigned {to,data,value,chainId} payloads for the wallet to sign.
    /// Every method takes the target <paramref name="chainId"/> so the right contract addresses and the
    /// EIP-155 chainId end up in the payload (a campaign lives on exactly one chain).</summary>
    public interface ITransactionBuilder
    {
        /// <summary>The USDT (ERC20) address on the given chain.</summary>
        string UsdtAddress(int chainId);
        /// <summary>The CrowdFundingPlatform address on the given chain.</summary>
        string PlatformAddress(int chainId);

        PreparedTransactionDto BuildDonate(int chainId, string campaignAddress, BigInteger amount);
        PreparedTransactionDto BuildApprove(int chainId, string spender, BigInteger amount);

        // Platform
        PreparedTransactionDto BuildPublish(int chainId, BigInteger fundingTarget, BigInteger endAtUnix, byte category);

        // Campaign governance / lifecycle
        PreparedTransactionDto BuildCreateProposal(int chainId, string campaignAddress, IReadOnlyList<byte[]> ipfsCids, BigInteger amount, BigInteger endAtUnix);
        PreparedTransactionDto BuildVote(int chainId, string campaignAddress, bool isFor);
        PreparedTransactionDto BuildExecuteProposal(int chainId, string campaignAddress);
        PreparedTransactionDto BuildSyncState(int chainId, string campaignAddress);
        PreparedTransactionDto BuildWithdraw(int chainId, string campaignAddress);
        PreparedTransactionDto BuildWithdrawCreatorFee(int chainId, string campaignAddress);
    }
}
