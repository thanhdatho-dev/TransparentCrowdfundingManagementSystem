using System.Numerics;
using System.Text.Json;
using Application.DTOs.Notifications;
using Application.Interfaces.Blockchain;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Blockchain.Indexing
{
    /// <summary>
    /// Reconciles the cached campaign mirror with the chain's authoritative snapshot
    /// (getCampaignInfo + getProposals). Complements the event indexer: events give fast,
    /// incremental updates + activity rows; this heals drift and fills what events omit
    /// (proposal amount, ipfsCIDs, exact tallies). The chain is the source of truth.
    /// </summary>
    public class ChainReconciler
    {
        // Blocks scanned per cycle when backfilling missed votes (chunked by MaxBlockRange under the
        // hood). Bounds per-cycle RPC; the scan resumes from a saved cursor across cycles.
        private const int VoteBackfillBlocksPerCycle = 1000;

        private readonly ApplicationDbContext _context;
        private readonly IChainSyncReader _reader;
        private readonly IndexerProgressStore _progress;
        private readonly INotificationService _notifications;
        private readonly IChainRegistry _registry;
        private readonly ILogger<ChainReconciler> _logger;

        public ChainReconciler(
            ApplicationDbContext context,
            IChainSyncReader reader,
            IndexerProgressStore progress,
            INotificationService notifications,
            IChainRegistry registry,
            ILogger<ChainReconciler> logger)
        {
            _context = context;
            _reader = reader;
            _progress = progress;
            _notifications = notifications;
            _registry = registry;
            _logger = logger;
        }

        /// <summary>Reconcile every linked, published campaign. Each campaign is isolated so one
        /// bad RPC read doesn't abort the rest of the cycle.</summary>
        public async Task ReconcileAllAsync(CancellationToken ct)
        {
            var campaigns = await _context.Campaigns
                .Where(c => c.OnChainAddress != null && c.Web2Status == CampaignWeb2Status.PUBLISHED)
                .ToListAsync(ct).ConfigureAwait(false);

            foreach (var campaign in campaigns)
            {
                if (ct.IsCancellationRequested) break;
                try
                {
                    await ReconcileAsync(campaign, ct).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Chain reconcile failed for campaign {Address}; will retry next cycle.",
                        campaign.OnChainAddress);
                }
            }
        }

        /// <summary>Reconcile a single tracked campaign from the chain and persist.</summary>
        public async Task ReconcileAsync(Campaign campaign, CancellationToken ct)
        {
            var address = campaign.OnChainAddress!;
            if (!_registry.TryGet(campaign.ChainId, out var chain))
            {
                _logger.LogWarning("Skipping reconcile for {Address}: no chain configured for chainId {ChainId}.",
                    address, campaign.ChainId);
                return;
            }
            var chainId = campaign.ChainId;

            var info = await _reader.GetCampaignInfoAsync(chainId, address, ct).ConfigureAwait(false);
            campaign.SyncFromChain(
                info.State, info.FundingTarget, info.FundedAmount, info.SpentAmount, info.Snapshot,
                info.QuorumPercent, info.StartAt, info.EndAt, info.SpendingDeadline,
                info.DonorCount, info.ProposalCount);

            var chainProposals = await _reader.GetProposalsAsync(chainId, address, ct).ConfigureAwait(false);
            foreach (var cp in chainProposals)
            {
                var cidsJson = JsonSerializer.Serialize(cp.IpfsCids);
                var existing = await _context.Proposals
                    .FirstOrDefaultAsync(p => p.CampaignId == campaign.Id && p.OnChainProposalId == cp.Id, ct)
                    .ConfigureAwait(false);

                if (existing is null)
                {
                    var proposal = Proposal.Index(campaign.Id, cp.Id, cp.Amount, cp.StartAt, cp.EndAt, cidsJson);
                    proposal.Reconcile(cp.Amount, cp.ForVotes, cp.AgainstVotes, cp.StartAt, cp.EndAt, cidsJson, cp.State);
                    _context.Proposals.Add(proposal);
                }
                else
                {
                    existing.Reconcile(cp.Amount, cp.ForVotes, cp.AgainstVotes, cp.StartAt, cp.EndAt, cidsJson, cp.State);
                }
            }

            await ReconcileDonationsAsync(campaign, chainId, address, ct).ConfigureAwait(false);

            // Persist aggregates + proposals + donations first: the vote backfill below queries the
            // persisted proposals (FK target) and donations (vote weight) by content, so they must
            // be in the DB, not just tracked-but-unsaved.
            await _context.SaveChangesAsync(ct).ConfigureAwait(false);

            await NotifyNewProposalsAsync(campaign, address, chainProposals.Count, ct).ConfigureAwait(false);
            await ReconcileVotesAsync(campaign, chain, address, chainProposals, ct).ConfigureAwait(false);
            await ReconcileDonationLogsAsync(campaign, chain, address, ct).ConfigureAwait(false);
        }

        /// <summary>
        /// Attach the real tx hash to donations the view-call backfill could only record hashless.
        /// <see cref="ReconcileDonationsAsync"/> makes donations appear immediately, but a view call
        /// can't return the originating transaction, so those rows are synthetic (no explorer link).
        /// Here we re-scan <c>Donated</c> logs (which carry the tx hash) and insert the authoritative
        /// row; the synthetic copy is then dropped by the same-key logic on the next cycle. We only
        /// scan while a synthetic row remains, incrementally from a saved cursor, a bounded number of
        /// blocks per cycle — so the free-tier RPC isn't hammered. Dedup is by (campaign, txHash,
        /// logIndex), exactly as the forward indexer, so the two paths never double-insert.
        /// </summary>
        private async Task ReconcileDonationLogsAsync(Campaign campaign, ChainContext chain, string address, CancellationToken ct)
        {
            // Filter on the column (StartsWith → SQL LIKE), not the computed IsReconciled property,
            // which EF can't translate to SQL.
            var hasSynthetic = await _context.Donations
                .AnyAsync(d => d.CampaignId == campaign.Id && d.TxHash.StartsWith(Donation.ReconciledTxPrefix), ct)
                .ConfigureAwait(false);
            if (!hasSynthetic) return; // every donation already has its authoritative event row

            var cursorKey = $"donation-logs:{address.ToLowerInvariant()}";
            var head = await _reader.GetLatestConfirmedBlockAsync(chain.ChainId, ct).ConfigureAwait(false);
            var cursor = await _progress.GetLastProcessedBlockAsync(cursorKey, ct).ConfigureAwait(false) ?? chain.Options.StartBlock;
            if (cursor >= head) return; // swept the confirmed range; remaining synthetics' logs aren't confirmed yet

            var from = Math.Max(cursor, chain.Options.StartBlock);
            var to = Math.Min(from + VoteBackfillBlocksPerCycle, head);
            var step = Math.Max(1, chain.Options.MaxBlockRange);
            var added = 0;

            for (var b = from; b <= to; b += step)
            {
                var end = Math.Min(b + step - 1, to);
                var donations = await _reader.GetDonatedEventsAsync(chain.ChainId, address, b, end, ct).ConfigureAwait(false);
                foreach (var cd in donations)
                    if (await UpsertDonationLogAsync(campaign, address, cd, ct).ConfigureAwait(false)) added++;
            }

            await _progress.SaveProgressAsync(cursorKey, to, DateTime.UtcNow, ct).ConfigureAwait(false);
            if (added > 0)
                _logger.LogInformation("Donation hash backfill: +{Added} rows for {Address} (blocks {From}-{To}).",
                    added, address, from, to);
        }

        /// <summary>Insert the authoritative (real tx hash) donation row if it isn't already present.
        /// The synthetic view-call copy for the same donation is removed by <see cref="ReconcileDonationsAsync"/>
        /// on the next cycle (same donor/amount/timestamp key, now superseded).</summary>
        private async Task<bool> UpsertDonationLogAsync(Campaign campaign, string address, ChainDonationLog cd, CancellationToken ct)
        {
            var txHash = cd.TxHash.ToLowerInvariant();
            var exists = await _context.Donations
                .AnyAsync(d => d.CampaignId == campaign.Id && d.TxHash == txHash && d.LogIndex == cd.LogIndex, ct)
                .ConfigureAwait(false);
            if (exists) return false; // the forward indexer already recorded this exact tx

            _context.Donations.Add(Donation.Index(
                campaign.Id, address, cd.Donor, cd.Amount, cd.DonatedAt, txHash, cd.BlockNumber, cd.LogIndex));
            await _context.SaveChangesAsync(ct).ConfigureAwait(false);
            return true;
        }

        /// <summary>Notify donors when a new spending proposal is opened (#3 / #10). Like the donation
        /// notification, this fires from the reconciler (no indexer lag), exactly-once via a per-campaign
        /// cursor of "proposals notified", baselined on first sight so existing proposals don't re-notify.</summary>
        private async Task NotifyNewProposalsAsync(Campaign campaign, string address, int chainCount, CancellationToken ct)
        {
            var key = $"proposal-notify:{address.ToLowerInvariant()}";
            var notified = await _progress.GetLastProcessedBlockAsync(key, ct).ConfigureAwait(false);

            if (notified is null)
            {
                await _progress.SaveProgressAsync(key, chainCount, DateTime.UtcNow, ct).ConfigureAwait(false);
                return;
            }
            if (chainCount <= notified.Value) return;

            var name = !string.IsNullOrWhiteSpace(campaign.Title) ? campaign.Title : "Một chiến dịch bạn ủng hộ";
            await _notifications.NotifyCampaignDonorsAsync(
                campaign.Id,
                new NotificationContent(
                    NotificationType.NewProposal,
                    "Đề xuất chi tiêu mới",
                    $"\"{name}\" vừa mở một đề xuất chi tiêu để bạn bỏ phiếu.",
                    Link: $"/campaigns/{address}",
                    Metadata: new { address }),
                excludeWallet: null, ct).ConfigureAwait(false);

            await _progress.SaveProgressAsync(key, chainCount, DateTime.UtcNow, ct).ConfigureAwait(false);
        }

        /// <summary>
        /// Backfill <c>Voted</c> rows the forward indexer missed (campaign linked after a vote block, or
        /// re-indexed from a later start). The contract has no voter-enumeration view, so — unlike
        /// donations — votes can only be recovered by re-scanning logs. We only scan when there's a gap
        /// (DB vote-weight total &lt; on-chain tally total), and do it incrementally from a saved cursor,
        /// a bounded number of blocks per cycle, so the free-tier RPC isn't hammered. Dedup is by
        /// (proposal, voter); the forward indexer and this path both check before inserting.
        /// </summary>
        private async Task ReconcileVotesAsync(
            Campaign campaign, ChainContext chain, string address, IReadOnlyList<ChainProposal> chainProposals, CancellationToken ct)
        {
            var chainTally = chainProposals.Aggregate(BigInteger.Zero, (s, p) => s + p.ForVotes + p.AgainstVotes);
            if (chainTally == BigInteger.Zero) return; // nobody has voted yet

            var dbWeights = await _context.Votes
                .Where(v => v.CampaignId == campaign.Id)
                .Select(v => v.Weight)
                .ToListAsync(ct).ConfigureAwait(false);
            var dbTally = dbWeights.Aggregate(BigInteger.Zero, (s, w) => s + w);
            if (dbTally >= chainTally) return; // no gap — the forward indexer already has every vote

            var cursorKey = $"votes:{address.ToLowerInvariant()}";
            var head = await _reader.GetLatestConfirmedBlockAsync(chain.ChainId, ct).ConfigureAwait(false);
            var cursor = await _progress.GetLastProcessedBlockAsync(cursorKey, ct).ConfigureAwait(false) ?? chain.Options.StartBlock;
            if (cursor >= head) return; // already swept the full range once; nothing more we can do here

            var from = Math.Max(cursor, chain.Options.StartBlock);
            var to = Math.Min(from + VoteBackfillBlocksPerCycle, head);
            var step = Math.Max(1, chain.Options.MaxBlockRange);
            var added = 0;

            for (var b = from; b <= to; b += step)
            {
                var end = Math.Min(b + step - 1, to);
                var votes = await _reader.GetVotedEventsAsync(chain.ChainId, address, b, end, ct).ConfigureAwait(false);
                foreach (var cv in votes)
                    if (await UpsertVoteAsync(campaign, cv, ct).ConfigureAwait(false)) added++;
            }

            // Advance the cursor (also flushes the new vote rows — shared DbContext).
            await _progress.SaveProgressAsync(cursorKey, to, DateTime.UtcNow, ct).ConfigureAwait(false);
            if (added > 0)
                _logger.LogInformation("Vote backfill: +{Added} rows for {Address} (blocks {From}-{To}).",
                    added, address, from, to);
        }

        /// <summary>Insert a missing vote row. Weight = the voter's donation to this campaign (the
        /// contract freezes vote weight at activation), matching the forward indexer's computation.</summary>
        private async Task<bool> UpsertVoteAsync(Campaign campaign, ChainVote cv, CancellationToken ct)
        {
            var proposal = await _context.Proposals
                .FirstOrDefaultAsync(p => p.CampaignId == campaign.Id && p.OnChainProposalId == cv.ProposalId, ct)
                .ConfigureAwait(false);
            if (proposal is null) return false;

            var voter = cv.Voter.ToLowerInvariant();
            var exists = await _context.Votes
                .AnyAsync(v => v.ProposalId == proposal.Id && v.VoterWalletAddress == voter, ct)
                .ConfigureAwait(false);
            if (exists) return false;

            var weights = await _context.Donations
                .Where(d => d.CampaignId == campaign.Id && d.DonorWalletAddress == voter)
                .Select(d => d.Amount)
                .ToListAsync(ct).ConfigureAwait(false);
            var weight = weights.Aggregate(BigInteger.Zero, (a, b) => a + b);

            _context.Votes.Add(Vote.Index(proposal.Id, campaign.Id, voter, cv.IsFor, weight, cv.VotedAt, cv.TxHash));
            return true;
        }

        /// <summary>
        /// Heal the donation activity list against <c>getDonations()</c>. The event indexer is the
        /// primary source, but it only records a <c>Donated</c> log if the campaign row already existed
        /// when that block was tailed — so donations made before the creator linked the clone (or while
        /// the indexer lagged past that block) are never captured by events. We backfill those as
        /// synthetic rows, and drop the synthetic copies again once the authoritative event-indexed row
        /// shows up, so the list converges to exactly the chain's set without double-counting.
        /// Aggregates (fundedAmount/donorCount) are not derived from these rows — they come from
        /// <c>getCampaignInfo</c> in <see cref="Campaign.SyncFromChain"/> — so backfilling is list-only.
        /// </summary>
        private async Task ReconcileDonationsAsync(Campaign campaign, int chainId, string address, CancellationToken ct)
        {
            var chain = await _reader.GetDonationsAsync(chainId, address, ct).ConfigureAwait(false);

            var existing = await _context.Donations
                .Where(d => d.CampaignId == campaign.Id)
                .ToListAsync(ct).ConfigureAwait(false);

            var chainByKey = chain
                .GroupBy(d => DonationKey(d.Donor, d.DonatedAt, d.Amount))
                .ToDictionary(g => g.Key, g => g.ToList());
            var dbByKey = existing
                .GroupBy(d => DonationKey(d.DonorWalletAddress, d.DonatedAt, d.Amount))
                .ToDictionary(g => g.Key, g => g.ToList());

            // Backfill donations the event indexer missed.
            foreach (var (key, group) in chainByKey)
            {
                var dbCount = dbByKey.TryGetValue(key, out var rows) ? rows.Count : 0;
                for (var i = dbCount; i < group.Count; i++)
                {
                    var cd = group[i];
                    _context.Donations.Add(
                        Donation.Reconcile(campaign.Id, address, cd.Donor, cd.Amount, cd.DonatedAt));
                }
            }

            // Drop synthetic backfills now superseded by the authoritative event-indexed row(s).
            foreach (var (key, rows) in dbByKey)
            {
                var chainCount = chainByKey.TryGetValue(key, out var g) ? g.Count : 0;
                var excess = rows.Count - chainCount;
                if (excess <= 0) continue;
                foreach (var synthetic in rows.Where(r => r.IsReconciled).Take(excess))
                    _context.Donations.Remove(synthetic);
            }

            await NotifyNewDonationsAsync(campaign, address, chain.Count, ct).ConfigureAwait(false);
        }

        /// <summary>
        /// Notify the creator of new donations (#2). This runs from the reconciler — a view call with
        /// no block-range limit — rather than the event indexer, which lags hours behind on the free
        /// RPC tier and would deliver donation notifications far too late (or never, if re-indexed past).
        /// Exactly-once via a per-campaign cursor of "donations notified so far"; the cursor is baselined
        /// to the current count on first sight so pre-existing donations don't retro-notify.
        /// </summary>
        private async Task NotifyNewDonationsAsync(Campaign campaign, string address, int chainCount, CancellationToken ct)
        {
            var key = $"donation-notify:{address.ToLowerInvariant()}";
            var notified = await _progress.GetLastProcessedBlockAsync(key, ct).ConfigureAwait(false);

            if (notified is null) // first sight — baseline, don't notify retroactively
            {
                await _progress.SaveProgressAsync(key, chainCount, DateTime.UtcNow, ct).ConfigureAwait(false);
                return;
            }
            if (chainCount <= notified.Value) return; // nothing new

            var delta = chainCount - (int)notified.Value;
            var name = !string.IsNullOrWhiteSpace(campaign.Title) ? campaign.Title : "Chiến dịch của bạn";
            await _notifications.NotifyAsync(
                [campaign.CreatorWalletAddress],
                new NotificationContent(
                    NotificationType.NewDonation,
                    "Nhận được quyên góp mới",
                    delta == 1
                        ? $"\"{name}\" vừa nhận được một khoản quyên góp mới."
                        : $"\"{name}\" vừa nhận được {delta} khoản quyên góp mới.",
                    Link: $"/campaigns/{address}",
                    Metadata: new { address }),
                ct).ConfigureAwait(false);

            await _progress.SaveProgressAsync(key, chainCount, DateTime.UtcNow, ct).ConfigureAwait(false);
        }

        // Content identity of a donation, shared by the event-indexed and view-read sources.
        // donatedAt == the donation's block.timestamp in both (the contract stores block.timestamp),
        // so (donor, donatedAt, amount) lines the two sources up exactly.
        private static string DonationKey(string donor, DateTime donatedAt, System.Numerics.BigInteger amount)
            => $"{donor.ToLowerInvariant()}|{donatedAt.Ticks}|{amount}";
    }
}
