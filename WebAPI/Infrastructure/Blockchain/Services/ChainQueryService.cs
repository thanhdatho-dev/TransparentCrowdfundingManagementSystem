using System.Numerics;
using Application.Interfaces.Blockchain;
using Domain.Enums;
using Infrastructure.Blockchain.Contracts.CampaignContract;
using Infrastructure.Blockchain.Contracts.Erc20;
using Infrastructure.Blockchain.Contracts.PlatformContract;
using Nethereum.Web3;

namespace Infrastructure.Blockchain.Services
{
    /// <summary>Read-only chain access via per-chain JSON-RPC endpoints (no account needed).
    /// Resolves the right <see cref="ChainContext"/> from <see cref="IChainRegistry"/> per call.</summary>
    public class ChainQueryService : IChainQueryService
    {
        private readonly IChainRegistry _registry;
        private volatile string? _platformOwner; // cached; singleton service, owner rarely changes

        public ChainQueryService(IChainRegistry registry) => _registry = registry;

        public async Task<string> GetPlatformOwnerAsync(CancellationToken ct = default)
        {
            if (_platformOwner is not null) return _platformOwner;
            var chain = _registry.Primary;
            var handler = chain.Web3.Eth.GetContractQueryHandler<OwnerFunction>();
            var owner = await handler.QueryAsync<string>(chain.Options.PlatformAddress, new OwnerFunction()).ConfigureAwait(false);
            return _platformOwner = owner;
        }

        public async Task<CampaignState> GetCampaignStateAsync(int chainId, string campaignAddress, CancellationToken ct = default)
        {
            var web3 = _registry.Get(chainId).Web3;
            var handler = web3.Eth.GetContractQueryHandler<StateFunction>();
            var raw = await handler.QueryAsync<byte>(campaignAddress, new StateFunction()).ConfigureAwait(false);
            return (CampaignState)raw;
        }

        public Task<BigInteger> GetAllowanceAsync(int chainId, string owner, string spender, CancellationToken ct = default)
        {
            var chain = _registry.Get(chainId);
            var handler = chain.Web3.Eth.GetContractQueryHandler<AllowanceFunction>();
            return handler.QueryAsync<BigInteger>(chain.Options.UsdtAddress,
                new AllowanceFunction { Owner = owner, Spender = spender });
        }

        public Task<BigInteger> GetUsdtBalanceAsync(int chainId, string owner, CancellationToken ct = default)
        {
            var chain = _registry.Get(chainId);
            var handler = chain.Web3.Eth.GetContractQueryHandler<BalanceOfFunction>();
            return handler.QueryAsync<BigInteger>(chain.Options.UsdtAddress,
                new BalanceOfFunction { Account = owner });
        }

        public Task<bool> IsDonorAsync(int chainId, string campaignAddress, string account, CancellationToken ct = default)
        {
            var web3 = _registry.Get(chainId).Web3;
            var handler = web3.Eth.GetContractQueryHandler<IsDonorFunction>();
            return handler.QueryAsync<bool>(campaignAddress,
                new IsDonorFunction { Account = account });
        }
    }
}
