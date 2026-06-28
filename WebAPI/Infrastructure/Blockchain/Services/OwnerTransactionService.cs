using System.Numerics;
using Application.Interfaces.Blockchain;
using Infrastructure.Blockchain.Contracts.Erc20;
using Infrastructure.Blockchain.Contracts.PlatformContract;
using Nethereum.Contracts;

namespace Infrastructure.Blockchain.Services
{
    /// <summary>
    /// Signs OWNER-ONLY platform ops with the secured owner key, on whichever chain the campaign
    /// lives on (resolved from the <see cref="IChainRegistry"/>). The signing Web3 reuses the chain's
    /// read-client transport (avoids socket churn / TLS-intercepting-proxy handshake failures).
    /// </summary>
    public class OwnerTransactionService : IOwnerTransactionService
    {
        private readonly IChainRegistry _registry;

        public OwnerTransactionService(IChainRegistry registry) => _registry = registry;

        public Task<string> BanCampaignAsync(int chainId, string campaignAddress, CancellationToken ct = default)
        {
            var chain = _registry.Get(chainId);
            return SendAsync(chain, new BanCampaignFunction { Campaign = campaignAddress }, "banCampaign", chain.Options.PlatformAddress, ct);
        }

        public Task<string> PauseAsync(int chainId, CancellationToken ct = default)
        {
            var chain = _registry.Get(chainId);
            return SendAsync(chain, new PauseFunction(), "pause", chain.Options.PlatformAddress, ct);
        }

        public Task<string> UnpauseAsync(int chainId, CancellationToken ct = default)
        {
            var chain = _registry.Get(chainId);
            return SendAsync(chain, new UnpauseFunction(), "unpause", chain.Options.PlatformAddress, ct);
        }

        public async Task<string> MintTestUsdtAsync(int chainId, string to, BigInteger amount, CancellationToken ct = default)
        {
            // Fire-and-forget: broadcast the mint and return the hash immediately (don't block the
            // HTTP request on the ~15s receipt wait).
            var chain = _registry.Get(chainId);
            var handler = chain.OwnerWeb3().Eth.GetContractTransactionHandler<MintFunction>();
            return await handler
                .SendRequestAsync(chain.Options.UsdtAddress, new MintFunction { To = to, Amount = amount })
                .ConfigureAwait(false);
        }

        private async Task<string> SendAsync<TFunc>(ChainContext chain, TFunc function, string label, string toContract, CancellationToken ct)
            where TFunc : FunctionMessage, new()
        {
            var handler = chain.OwnerWeb3().Eth.GetContractTransactionHandler<TFunc>();

            // Honor cancellation on the (potentially long) receipt wait so shutdown isn't blocked.
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var receipt = await handler
                .SendRequestAndWaitForReceiptAsync(toContract, function, cts)
                .ConfigureAwait(false);

            // A mined-but-reverted tx returns a status-0 receipt (no exception). Treat it as a
            // failure so callers (e.g. the auto-ban worker) retry instead of marking success.
            if (receipt.Status is null || receipt.Status.Value.IsZero)
                throw new InvalidOperationException(
                    $"Owner op '{label}' reverted on-chain (tx {receipt.TransactionHash}).");

            return receipt.TransactionHash;
        }
    }
}
