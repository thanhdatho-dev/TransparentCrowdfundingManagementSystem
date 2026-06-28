using Infrastructure.Options;
using Microsoft.Extensions.Options;
using Nethereum.JsonRpc.Client;
using Nethereum.Web3;
using Nethereum.Web3.Accounts;

namespace Infrastructure.Blockchain
{
    /// <summary>One configured chain: its options, a shared read Web3 client, and the owner account
    /// (for owner-signed ops on that chain). Web3 clients are thread-safe → one per chain process-wide.</summary>
    public sealed class ChainContext
    {
        public ChainOptions Options { get; }
        public Web3 Web3 { get; }
        public int ChainId => Options.ChainId;

        private readonly Account? _ownerAccount;

        public ChainContext(ChainOptions options, string? ownerPrivateKey)
        {
            Options = options;
            Web3 = new Web3(options.RpcUrl);
            _ownerAccount = string.IsNullOrWhiteSpace(ownerPrivateKey)
                ? null
                : new Account(ownerPrivateKey, options.ChainId);
        }

        /// <summary>A signing Web3 for owner-only writes on THIS chain, reusing the read client's
        /// transport (avoids socket churn / TLS-intercepting-proxy handshake failures).</summary>
        public Web3 OwnerWeb3()
        {
            if (_ownerAccount is null)
                throw new InvalidOperationException("Web3:OwnerPrivateKey is not configured — required for owner-only operations.");
            return new Web3(_ownerAccount, Web3.Client);
        }
    }

    public interface IChainRegistry
    {
        /// <summary>All configured chains (order = config order; first is primary).</summary>
        IReadOnlyList<ChainContext> Chains { get; }
        /// <summary>The first configured chain — used by services not yet made per-campaign.</summary>
        ChainContext Primary { get; }
        ChainContext Get(int chainId);
        bool TryGet(int chainId, out ChainContext context);
    }

    public sealed class ChainRegistry : IChainRegistry
    {
        private readonly Dictionary<int, ChainContext> _byId;

        public IReadOnlyList<ChainContext> Chains { get; }
        public ChainContext Primary => Chains[0];

        public ChainRegistry(IOptions<Web3Options> options)
        {
            var o = options.Value;
            var list = o.Chains
                .Where(c => !string.IsNullOrWhiteSpace(c.RpcUrl) && !c.RpcUrl.Contains("REPLACE_WITH"))
                .Select(c => new ChainContext(c, o.OwnerPrivateKey))
                .ToList();
            if (list.Count == 0)
                throw new InvalidOperationException("Web3:Chains is empty or has no configured RpcUrl.");
            Chains = list;
            _byId = list.ToDictionary(c => c.ChainId);
        }

        public ChainContext Get(int chainId) =>
            _byId.TryGetValue(chainId, out var c)
                ? c
                : throw new KeyNotFoundException($"No chain configured for chainId {chainId}.");

        public bool TryGet(int chainId, out ChainContext context) => _byId.TryGetValue(chainId, out context!);
    }
}
