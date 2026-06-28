namespace Infrastructure.Options
{
    /// <summary>One on-chain network the backend indexes/serves. The platform contract is deployed
    /// per chain; campaigns are tagged with <c>ChainId</c> so a single backend + DB serves many chains.</summary>
    public class ChainOptions
    {
        public int ChainId { get; set; }
        public string RpcUrl { get; set; } = null!;
        public string UsdtAddress { get; set; } = null!;
        public string PlatformAddress { get; set; } = null!;

        /// <summary>Confirmation lag the indexer waits before treating a block as final.</summary>
        public int ConfirmationBlocks { get; set; } = 5;

        /// <summary>Block to start back-filling from (the platform deployment block).</summary>
        public long StartBlock { get; set; }

        /// <summary>Max block span per <c>eth_getLogs</c> request (provider-capped; Alchemy free = 10).</summary>
        public int MaxBlockRange { get; set; } = 10;
    }
}
