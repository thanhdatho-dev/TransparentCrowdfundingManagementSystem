using System.Collections.Generic;

namespace Infrastructure.Options
{
    /// <summary>Bound from the "Web3" config section. Multi-chain: <see cref="Chains"/> lists every
    /// network this single backend indexes/serves. <see cref="OwnerPrivateKey"/> is shared (the same
    /// deployer owns every platform). Secrets belong in user-secrets / env.</summary>
    public class Web3Options
    {
        /// <summary>Every chain the backend talks to. The first entry is the "primary" chain.</summary>
        public List<ChainOptions> Chains { get; set; } = [];

        /// <summary>Owner key for owner-only ops (ban/pause), shared across chains. NEVER signs user money txs.</summary>
        public string? OwnerPrivateKey { get; set; }

        /// <summary>How often the reconciler refreshes linked campaigns from the chain (view calls).</summary>
        public int ReconcileIntervalSeconds { get; set; } = 60;

        // --- Primary-chain mirror (auto-filled from Chains[0] in DI) ---
        // Kept so services not yet made per-campaign keep reading the primary chain. Prefer the
        // ChainRegistry (per-chain) for anything new.
        public string RpcUrl { get; set; } = null!;
        public int ChainId { get; set; } = 11155111;
        public string UsdtAddress { get; set; } = null!;
        public string PlatformAddress { get; set; } = null!;
        public int ConfirmationBlocks { get; set; } = 5;
        public long StartBlock { get; set; }
        public int MaxBlockRange { get; set; } = 10;
    }
}
