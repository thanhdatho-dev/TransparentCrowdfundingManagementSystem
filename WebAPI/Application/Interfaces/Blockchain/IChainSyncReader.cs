namespace Application.Interfaces.Blockchain
{
    /// <summary>
    /// Reads a campaign's authoritative aggregate state directly from the chain (view calls),
    /// used by the reconciler to keep the cached mirror in sync with the contract. Each read targets
    /// the campaign's own <paramref name="chainId"/>.
    /// </summary>
    public interface IChainSyncReader
    {
        Task<ChainCampaignInfo> GetCampaignInfoAsync(int chainId, string campaignAddress, CancellationToken ct = default);
        Task<IReadOnlyList<ChainProposal>> GetProposalsAsync(int chainId, string campaignAddress, CancellationToken ct = default);
        Task<IReadOnlyList<ChainDonation>> GetDonationsAsync(int chainId, string campaignAddress, CancellationToken ct = default);

        /// <summary>Latest block minus the confirmation lag — the safe tip for log scans on the given chain.</summary>
        Task<long> GetLatestConfirmedBlockAsync(int chainId, CancellationToken ct = default);

        /// <summary>Scan <c>Voted</c> logs for a campaign over a block range (respect the provider's
        /// per-call block-range cap; chunk externally). Used by the reconciler's vote backfill.</summary>
        Task<IReadOnlyList<ChainVote>> GetVotedEventsAsync(int chainId, string campaignAddress, long fromBlock, long toBlock, CancellationToken ct = default);

        /// <summary>Scan <c>Donated</c> logs for a campaign over a block range — carries the real tx hash
        /// (unlike getDonations). Used by the reconciler to give backfilled donations an explorer link.</summary>
        Task<IReadOnlyList<ChainDonationLog>> GetDonatedEventsAsync(int chainId, string campaignAddress, long fromBlock, long toBlock, CancellationToken ct = default);

        /// <summary>Decode the campaign's <c>Donated</c> event(s) from a single (already-mined) tx receipt.
        /// Lets a donor's own donation be recorded the instant their tx confirms, with no indexer wait.
        /// Returns empty if the tx isn't mined yet or emits no matching event.</summary>
        Task<IReadOnlyList<ChainDonationLog>> GetDonatedEventsByTxAsync(int chainId, string campaignAddress, string txHash, CancellationToken ct = default);

        /// <summary>Decode the campaign's <c>Voted</c> event(s) from a single (already-mined) tx receipt,
        /// so a voter's own vote is recorded the instant their tx confirms (no indexer wait). Empty if
        /// the tx isn't mined yet or emits no matching event.</summary>
        Task<IReadOnlyList<ChainVote>> GetVotedEventsByTxAsync(int chainId, string campaignAddress, string txHash, CancellationToken ct = default);
    }
}
