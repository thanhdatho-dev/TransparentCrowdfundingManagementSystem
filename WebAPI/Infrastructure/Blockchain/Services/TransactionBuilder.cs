using System.Numerics;
using Application.DTOs.Blockchain;
using Application.Interfaces.Blockchain;
using Infrastructure.Blockchain.Contracts.CampaignContract;
using Infrastructure.Blockchain.Contracts.Erc20;
using Infrastructure.Blockchain.Contracts.PlatformContract;
using Nethereum.Contracts;

namespace Infrastructure.Blockchain.Services
{
    /// <summary>
    /// Encodes calldata into unsigned tx payloads. Uses Nethereum's typed function messages
    /// (CreateCallInput) to derive selector + ABI-encoded args, then returns {to,data,value,chainId}.
    /// The contract addresses + EIP-155 chainId come from the requested chain's <see cref="ChainContext"/>.
    /// </summary>
    public class TransactionBuilder : ITransactionBuilder
    {
        private readonly IChainRegistry _registry;

        public TransactionBuilder(IChainRegistry registry) => _registry = registry;

        public string UsdtAddress(int chainId) => _registry.Get(chainId).Options.UsdtAddress;
        public string PlatformAddress(int chainId) => _registry.Get(chainId).Options.PlatformAddress;

        public PreparedTransactionDto BuildDonate(int chainId, string campaignAddress, BigInteger amount) =>
            To(chainId, campaignAddress, new DonateFunction { Amount = amount });

        public PreparedTransactionDto BuildApprove(int chainId, string spender, BigInteger amount) =>
            To(chainId, UsdtAddress(chainId), new ApproveFunction { Spender = spender, Amount = amount });

        public PreparedTransactionDto BuildPublish(int chainId, BigInteger fundingTarget, BigInteger endAtUnix, byte category) =>
            To(chainId, PlatformAddress(chainId), new PublishCampaignFunction { FundingTarget = fundingTarget, EndAt = endAtUnix, Category = category });

        public PreparedTransactionDto BuildCreateProposal(int chainId, string campaignAddress, IReadOnlyList<byte[]> ipfsCids, BigInteger amount, BigInteger endAtUnix) =>
            To(chainId, campaignAddress, new CreateProposalFunction { IpfsCID = [.. ipfsCids], Amount = amount, EndAt = endAtUnix });

        public PreparedTransactionDto BuildVote(int chainId, string campaignAddress, bool isFor) =>
            To(chainId, campaignAddress, new CastVoteFunction { IsFor = isFor });

        public PreparedTransactionDto BuildExecuteProposal(int chainId, string campaignAddress) =>
            To(chainId, campaignAddress, new ExecuteProposalFunction());

        public PreparedTransactionDto BuildSyncState(int chainId, string campaignAddress) =>
            To(chainId, campaignAddress, new SyncStateFunction());

        public PreparedTransactionDto BuildWithdraw(int chainId, string campaignAddress) =>
            To(chainId, campaignAddress, new WithdrawFunction());

        public PreparedTransactionDto BuildWithdrawCreatorFee(int chainId, string campaignAddress) =>
            To(chainId, campaignAddress, new WithdrawCreatorFeeFunction());

        private static PreparedTransactionDto To<TFunc>(int chainId, string to, TFunc function) where TFunc : FunctionMessage, new() =>
            new()
            {
                To = to,
                Data = function.CreateCallInput(to).Data,
                Value = "0x0",
                ChainId = chainId
            };
    }
}
