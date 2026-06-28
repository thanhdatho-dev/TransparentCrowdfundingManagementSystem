using System.Numerics;
using Domain.Entities.Common;

namespace Domain.Entities
{
    /// <summary>Indexer projection of a <c>Donated</c> event. Append-only.</summary>
    public class Donation : BaseEntity
    {
        public Guid CampaignId { get; private set; }
        public Campaign? Campaign { get; private set; }
        public string CampaignAddress { get; private set; } = string.Empty;
        public string DonorWalletAddress { get; private set; } = string.Empty;
        public BigInteger Amount { get; private set; }
        public DateTime DonatedAt { get; private set; }
        public string TxHash { get; private set; } = string.Empty;
        public long BlockNumber { get; private set; }
        public int LogIndex { get; private set; }

        /// <summary>Synthetic tx-hash prefix for rows backfilled from <c>getDonations()</c> view calls
        /// rather than a <c>Donated</c> event log (the chain view has no tx hash). Lets the reconciler
        /// tell its own backfills apart from authoritative event-indexed rows.</summary>
        public const string ReconciledTxPrefix = "reconciled:";

        /// <summary>True when this row was backfilled by the reconciler (no source <c>Donated</c> log).</summary>
        public bool IsReconciled => TxHash.StartsWith(ReconciledTxPrefix, StringComparison.Ordinal);

        private Donation() { } // EF

        public static Donation Index(
            Guid campaignId, string campaignAddress, string donor, BigInteger amount,
            DateTime donatedAt, string txHash, long blockNumber, int logIndex)
            => new()
            {
                CampaignId = campaignId,
                CampaignAddress = campaignAddress.ToLowerInvariant(),
                DonorWalletAddress = donor.ToLowerInvariant(),
                Amount = amount,
                DonatedAt = donatedAt,
                TxHash = txHash.ToLowerInvariant(),
                BlockNumber = blockNumber,
                LogIndex = logIndex
            };

        /// <summary>Backfill a donation the event indexer missed, read live from <c>getDonations()</c>.
        /// Has no source tx, so it carries a unique synthetic <see cref="TxHash"/> (distinct per row to
        /// satisfy the unique <c>(TxHash, LogIndex)</c> index). The reconciler drops these once the
        /// authoritative event-indexed row arrives for the same donation.</summary>
        public static Donation Reconcile(
            Guid campaignId, string campaignAddress, string donor, BigInteger amount, DateTime donatedAt)
            => new()
            {
                CampaignId = campaignId,
                CampaignAddress = campaignAddress.ToLowerInvariant(),
                DonorWalletAddress = donor.ToLowerInvariant(),
                Amount = amount,
                DonatedAt = donatedAt,
                TxHash = ReconciledTxPrefix + Guid.NewGuid().ToString("N"),
                BlockNumber = 0,
                LogIndex = 0
            };
    }
}
