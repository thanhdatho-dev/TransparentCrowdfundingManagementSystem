using System.Numerics;
using Application.DTOs.Notifications;
using Application.DTOs.Realtime;
using Application.Interfaces.Realtime;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Blockchain;
using Infrastructure.Blockchain.Contracts.CampaignContract;
using Infrastructure.Blockchain.Contracts.PlatformContract;
using Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nethereum.Contracts;
using Nethereum.RPC.Eth.DTOs;
using Nethereum.Web3;

namespace Infrastructure.Blockchain.Indexing
{
    /// <summary>
    /// Tails the contract events into SQL for one block window. The chain is the source of
    /// truth; these handlers only mirror it. Idempotent: each row is keyed so re-processing
    /// an already-seen log is a no-op. Effective lifecycle (lazy FAIL/EXPIRED) is computed at
    /// read time via <see cref="Campaign.EffectiveState"/>, not stored here.
    /// </summary>
    public class CampaignEventIndexer
    {
        private readonly ApplicationDbContext _context;
        private readonly ChainContext _chain;
        private readonly ILogger<CampaignEventIndexer> _logger;
        private readonly IRealtimeNotifier _realtime;
        private readonly INotificationService _notifications;

        private readonly Dictionary<string, Campaign?> _campaignCache = new();
        private readonly Dictionary<long, DateTime> _blockTimeCache = new();

        // Constructed per chain per cycle by IndexerBackgroundService (ChainContext isn't a DI service).
        public CampaignEventIndexer(
            ApplicationDbContext context,
            ChainContext chain,
            ILogger<CampaignEventIndexer> logger,
            IRealtimeNotifier realtime,
            INotificationService notifications)
        {
            _context = context;
            _chain = chain;
            _logger = logger;
            _realtime = realtime;
            _notifications = notifications;
        }

        public int ChainId => _chain.ChainId;

        public async Task<long> GetLatestConfirmedBlockAsync()
        {
            var latest = await _chain.Web3.Eth.Blocks.GetBlockNumber.SendRequestAsync().ConfigureAwait(false);
            return (long)latest.Value - _chain.Options.ConfirmationBlocks;
        }

        public async Task ProcessRangeAsync(long fromBlock, long toBlock, CancellationToken ct)
        {
            // Dependency-ordered so referenced rows exist before referencing handlers run.
            await ProcessCampaignPublishedAsync(fromBlock, toBlock, ct).ConfigureAwait(false);
            await ProcessCampaignStateChangeAsync(fromBlock, toBlock, ct).ConfigureAwait(false);
            await ProcessNewProposalAsync(fromBlock, toBlock, ct).ConfigureAwait(false);
            await ProcessProposalStateChangeAsync(fromBlock, toBlock, ct).ConfigureAwait(false);
            await ProcessProposalExecutedAsync(fromBlock, toBlock, ct).ConfigureAwait(false);
            await ProcessDonatedAsync(fromBlock, toBlock, ct).ConfigureAwait(false);
            await ProcessVotedAsync(fromBlock, toBlock, ct).ConfigureAwait(false);
        }

        // ---- handlers ----

        private async Task ProcessCampaignPublishedAsync(long from, long to, CancellationToken ct)
        {
            var ev = _chain.Web3.Eth.GetEvent<CampaignPublishedEventDTO>(_chain.Options.PlatformAddress);
            var logs = await ev.GetAllChangesAsync(ev.CreateFilterInput(Block(from), Block(to))).ConfigureAwait(false);
            foreach (var log in logs)
            {
                var campaign = await ResolveCampaignAsync(log.Event.Campaign, ct).ConfigureAwait(false);
                if (campaign is null)
                {
                    // Not yet linked (creator calls POST /campaigns/link after publish). Skipped;
                    // funding params get reconciled on the next event once linked.
                    _logger.LogWarning("CampaignPublished for unlinked clone {Addr}", log.Event.Campaign);
                    continue;
                }
                campaign.IndexPublished(log.Event.FundingTarget, BlockNumber(log));

                // Anti-spoof: the creator declares the category in the publish tx, which selects the
                // on-chain withdraw policy. If it differs from the admin-approved category, the creator
                // may have published under a more lenient policy — surface it for admin review.
                if (log.Event.Category != (byte)campaign.Category)
                    _logger.LogWarning(
                        "CampaignPublished category mismatch for {Addr}: on-chain={OnChain}, approved={Approved}",
                        log.Event.Campaign, log.Event.Category, campaign.Category);
            }
            await _context.SaveChangesAsync(ct).ConfigureAwait(false);
        }

        private async Task ProcessCampaignStateChangeAsync(long from, long to, CancellationToken ct)
        {
            var ev = _chain.Web3.Eth.GetEvent<CampaignStateChangeEventDTO>();
            var logs = await ev.GetAllChangesAsync(ev.CreateFilterInput(Block(from), Block(to))).ConfigureAwait(false);
            var touched = new HashSet<Campaign>();
            foreach (var log in logs)
            {
                var campaign = await ResolveCampaignAsync(log.Log.Address, ct).ConfigureAwait(false);
                if (campaign is null) continue;
                var state = (CampaignState)log.Event.State;
                var at = await GetBlockTimeAsync(BlockNumber(log), ct).ConfigureAwait(false);
                var prevState = campaign.ChainState;
                var prevFunded = campaign.FundedAmount;
                campaign.IndexStateChange(state, log.Event.FundedAmount, at, BlockNumber(log));
                // Only notify when something actually changed → a retried window won't re-emit.
                if (campaign.ChainState != prevState || campaign.FundedAmount != prevFunded)
                    touched.Add(campaign);
            }
            await _context.SaveChangesAsync(ct).ConfigureAwait(false);

            foreach (var c in touched)
            {
                var state = c.EffectiveState(DateTime.UtcNow).ToString();
                await _realtime.NotifyStateAsync(new CampaignStateUpdate
                {
                    Address = c.OnChainAddress!,
                    State = state,
                    FundedAmount = c.FundedAmount.ToString(),
                    FundingTarget = c.FundingTarget.ToString(),
                    ProgressPercent = Progress(c.FundedAmount, c.FundingTarget)
                }, ct).ConfigureAwait(false);

                // #1 (web3) → creator + all donors.
                var content = new NotificationContent(
                    NotificationType.CampaignStateChanged,
                    "Trạng thái chiến dịch thay đổi",
                    $"Chiến dịch \"{Name(c)}\" {StateVi(state)}.",
                    Link: $"/campaigns/{c.OnChainAddress}",
                    Metadata: new { address = c.OnChainAddress, state });
                await _notifications.NotifyCampaignDonorsAsync(c.Id, content, c.CreatorWalletAddress, ct).ConfigureAwait(false);
                await _notifications.NotifyAsync([c.CreatorWalletAddress], content, ct).ConfigureAwait(false);
            }
        }

        private async Task ProcessNewProposalAsync(long from, long to, CancellationToken ct)
        {
            var ev = _chain.Web3.Eth.GetEvent<NewProposalCreatedEventDTO>();
            var logs = await ev.GetAllChangesAsync(ev.CreateFilterInput(Block(from), Block(to))).ConfigureAwait(false);
            foreach (var log in logs)
            {
                var campaign = await ResolveCampaignAsync(log.Log.Address, ct).ConfigureAwait(false);
                if (campaign is null) continue;

                var onChainId = (long)log.Event.Id;
                var exists = await _context.Proposals
                    .AnyAsync(p => p.CampaignId == campaign.Id && p.OnChainProposalId == onChainId, ct)
                    .ConfigureAwait(false);
                if (exists) continue;

                // amount + ipfsCIDs are not in the event; enrich from getProposals() later (TODO).
                var proposal = Proposal.Index(
                    campaign.Id, onChainId, BigInteger.Zero,
                    Unix(log.Event.StartAt), Unix(log.Event.EndAt), "[]");
                _context.Proposals.Add(proposal);
                campaign.IndexProposalCreated(BlockNumber(log));
            }
            await _context.SaveChangesAsync(ct).ConfigureAwait(false);
            // #3 (NewProposal → donors) is emitted by the ChainReconciler (view-call, no indexer lag),
            // so it doesn't wait hours for the forward indexer to reach the proposal's block.
        }

        private async Task ProcessProposalStateChangeAsync(long from, long to, CancellationToken ct)
        {
            var ev = _chain.Web3.Eth.GetEvent<ProposalStateChangeEventDTO>();
            var logs = await ev.GetAllChangesAsync(ev.CreateFilterInput(Block(from), Block(to))).ConfigureAwait(false);
            var touched = new Dictionary<Guid, (Campaign Campaign, Proposal Proposal)>();
            foreach (var log in logs)
            {
                var campaign = await ResolveCampaignAsync(log.Log.Address, ct).ConfigureAwait(false);
                if (campaign is null) continue;
                var onChainId = (long)log.Event.Id;
                var proposal = await _context.Proposals
                    .FirstOrDefaultAsync(p => p.CampaignId == campaign.Id && p.OnChainProposalId == onChainId, ct)
                    .ConfigureAwait(false);
                if (proposal is null) continue;
                proposal.SetState((ProposalState)log.Event.State);
                touched[proposal.Id] = (campaign, proposal);
            }
            await _context.SaveChangesAsync(ct).ConfigureAwait(false);

            // Proposal outcomes (APPROVED/FAIL) usually arrive with no accompanying Voted event,
            // so push the new state to subscribers here too — not only from the vote handler.
            foreach (var (campaign, proposal) in touched.Values)
            {
                await _realtime.NotifyVoteAsync(BuildVote(campaign, proposal), ct).ConfigureAwait(false);
                // #5 → donors: the proposal's state changed.
                await _notifications.NotifyCampaignDonorsAsync(campaign.Id, new NotificationContent(
                    NotificationType.ProposalStateChanged,
                    "Cập nhật đề xuất",
                    $"Một đề xuất chi tiêu trên \"{Name(campaign)}\" {ProposalStateVi(proposal.State)}.",
                    Link: $"/campaigns/{campaign.OnChainAddress}",
                    Metadata: new { address = campaign.OnChainAddress, proposalId = proposal.OnChainProposalId, state = proposal.State.ToString() }),
                    excludeWallet: null, ct).ConfigureAwait(false);
            }
        }

        private async Task ProcessProposalExecutedAsync(long from, long to, CancellationToken ct)
        {
            var ev = _chain.Web3.Eth.GetEvent<ProposalExecutedEventDTO>();
            var logs = await ev.GetAllChangesAsync(ev.CreateFilterInput(Block(from), Block(to))).ConfigureAwait(false);
            var touched = new Dictionary<Guid, (Campaign Campaign, Proposal Proposal)>();
            foreach (var log in logs)
            {
                var campaign = await ResolveCampaignAsync(log.Log.Address, ct).ConfigureAwait(false);
                if (campaign is null) continue;
                var onChainId = (long)log.Event.Id;
                var proposal = await _context.Proposals
                    .FirstOrDefaultAsync(p => p.CampaignId == campaign.Id && p.OnChainProposalId == onChainId, ct)
                    .ConfigureAwait(false);
                if (proposal is null) continue;
                proposal.SetAmount(log.Event.Amount);
                proposal.SetState(ProposalState.EXECUTED);
                campaign.IndexSpending(log.Event.Amount, BlockNumber(log));
                touched[proposal.Id] = (campaign, proposal);
            }
            await _context.SaveChangesAsync(ct).ConfigureAwait(false);

            // Push both the proposal's EXECUTED state and the campaign's new spend figure.
            foreach (var (campaign, proposal) in touched.Values)
            {
                await _realtime.NotifyVoteAsync(BuildVote(campaign, proposal), ct).ConfigureAwait(false);
                await _realtime.NotifyFundingAsync(BuildFunding(campaign), ct).ConfigureAwait(false);
            }
        }

        private async Task ProcessDonatedAsync(long from, long to, CancellationToken ct)
        {
            var ev = _chain.Web3.Eth.GetEvent<DonatedEventDTO>();
            var logs = await ev.GetAllChangesAsync(ev.CreateFilterInput(Block(from), Block(to))).ConfigureAwait(false);
            var touched = new HashSet<Campaign>();
            foreach (var log in logs)
            {
                var campaign = await ResolveCampaignAsync(log.Log.Address, ct).ConfigureAwait(false);
                if (campaign is null) continue;

                var txHash = log.Log.TransactionHash.ToLowerInvariant();
                var logIndex = (int)log.Log.LogIndex.Value;
                var dup = await _context.Donations
                    .AnyAsync(d => d.CampaignId == campaign.Id && d.TxHash == txHash && d.LogIndex == logIndex, ct)
                    .ConfigureAwait(false);
                if (dup) continue;

                var donor = log.Event.Donor.ToLowerInvariant();
                var isNewDonor = !await _context.Donations
                    .AnyAsync(d => d.CampaignId == campaign.Id && d.DonorWalletAddress == donor, ct)
                    .ConfigureAwait(false);

                var at = await GetBlockTimeAsync(BlockNumber(log), ct).ConfigureAwait(false);
                _context.Donations.Add(Donation.Index(
                    campaign.Id, campaign.OnChainAddress!, donor, log.Event.Amount,
                    at, txHash, BlockNumber(log), logIndex));
                campaign.IndexDonation(log.Event.Amount, isNewDonor, BlockNumber(log));
                touched.Add(campaign);
            }
            await _context.SaveChangesAsync(ct).ConfigureAwait(false);

            // #2 (NewDonation → creator) is emitted by the ChainReconciler (view-call, no indexer lag),
            // not here, so a donation notification doesn't wait hours for the forward indexer.
            foreach (var c in touched)
                await _realtime.NotifyFundingAsync(BuildFunding(c), ct).ConfigureAwait(false);
        }

        private async Task ProcessVotedAsync(long from, long to, CancellationToken ct)
        {
            var ev = _chain.Web3.Eth.GetEvent<VotedEventDTO>();
            var logs = await ev.GetAllChangesAsync(ev.CreateFilterInput(Block(from), Block(to))).ConfigureAwait(false);
            var touched = new Dictionary<Guid, (Campaign Campaign, Proposal Proposal)>();
            foreach (var log in logs)
            {
                var campaign = await ResolveCampaignAsync(log.Log.Address, ct).ConfigureAwait(false);
                if (campaign is null) continue;

                var onChainId = (long)log.Event.ProposalId;
                var proposal = await _context.Proposals
                    .FirstOrDefaultAsync(p => p.CampaignId == campaign.Id && p.OnChainProposalId == onChainId, ct)
                    .ConfigureAwait(false);
                if (proposal is null) continue;

                var voter = log.Event.Donor.ToLowerInvariant();
                var dup = await _context.Votes
                    .AnyAsync(v => v.ProposalId == proposal.Id && v.VoterWalletAddress == voter, ct)
                    .ConfigureAwait(false);
                if (dup) continue;

                // Vote weight = the voter's donation to this campaign (frozen once ACTIVE).
                var weights = await _context.Donations
                    .Where(d => d.CampaignId == campaign.Id && d.DonorWalletAddress == voter)
                    .Select(d => d.Amount).ToListAsync(ct).ConfigureAwait(false);
                var weight = weights.Aggregate(BigInteger.Zero, (a, b) => a + b);

                var at = await GetBlockTimeAsync(BlockNumber(log), ct).ConfigureAwait(false);
                _context.Votes.Add(Vote.Index(
                    proposal.Id, campaign.Id, voter, log.Event.IsFor, weight, at, log.Log.TransactionHash));

                if (log.Event.IsFor) proposal.UpdateTally(proposal.ForVotes + weight, proposal.AgainstVotes);
                else proposal.UpdateTally(proposal.ForVotes, proposal.AgainstVotes + weight);

                touched[proposal.Id] = (campaign, proposal); // last tally per proposal in this window
            }
            await _context.SaveChangesAsync(ct).ConfigureAwait(false);

            foreach (var (campaign, proposal) in touched.Values)
                await _realtime.NotifyVoteAsync(BuildVote(campaign, proposal), ct).ConfigureAwait(false);
        }

        // ---- helpers ----

        private static CampaignFundingUpdate BuildFunding(Campaign c) => new()
        {
            Address = c.OnChainAddress!,
            FundedAmount = c.FundedAmount.ToString(),
            FundingTarget = c.FundingTarget.ToString(),
            SpentAmount = c.SpentAmount.ToString(),
            ProgressPercent = Progress(c.FundedAmount, c.FundingTarget),
            DonorCount = c.DonorCount,
            State = c.EffectiveState(DateTime.UtcNow).ToString()
        };

        private static ProposalVoteUpdate BuildVote(Campaign campaign, Proposal proposal) => new()
        {
            Address = campaign.OnChainAddress!,
            OnChainProposalId = proposal.OnChainProposalId,
            ForVotes = proposal.ForVotes.ToString(),
            AgainstVotes = proposal.AgainstVotes.ToString(),
            QuorumPercent = campaign.QuorumPercent,
            State = proposal.State.ToString()
        };

        // A human label for notifications — the linked metadata title, or a short address fallback.
        private static string Name(Campaign c) =>
            !string.IsNullOrWhiteSpace(c.Title) ? c.Title
            : c.OnChainAddress is { Length: > 10 } a ? $"{a[..6]}…{a[^4..]}" : "chiến dịch của bạn";

        // Vietnamese phrasing for the on-chain campaign state inside the notification sentence.
        private static string StateVi(string state) => state switch
        {
            "FUNDING" => "đang gây quỹ",
            "ACTIVE" => "đang hoạt động",
            "FAIL" => "đã gây quỹ thất bại",
            "BANNED" => "đã bị cấm",
            "COMPLETED" => "đã hoàn thành",
            "EXPIRED" => "đã hết hạn",
            _ => "vừa thay đổi trạng thái"
        };

        // Vietnamese phrasing for a proposal's state inside the notification sentence.
        private static string ProposalStateVi(ProposalState s) => s switch
        {
            ProposalState.VOTING => "đang được bỏ phiếu",
            ProposalState.APPROVED => "đã được duyệt",
            ProposalState.FAIL => "không đạt",
            ProposalState.EXECUTED => "đã được giải ngân",
            _ => "vừa thay đổi trạng thái"
        };

        private static BlockParameter Block(long n) => new((ulong)n);
        private static double Progress(BigInteger funded, BigInteger target)
        {
            if (target <= BigInteger.Zero) return 0;
            return Math.Round(Math.Min((double)funded / (double)target * 100d, 100d), 2);
        }
        private static long BlockNumber<T>(EventLog<T> log) where T : class, new() => (long)log.Log.BlockNumber.Value;
        private static DateTime Unix(BigInteger seconds) => DateTimeOffset.FromUnixTimeSeconds((long)seconds).UtcDateTime;

        private async Task<Campaign?> ResolveCampaignAsync(string address, CancellationToken ct)
        {
            address = address.ToLowerInvariant();
            if (_campaignCache.TryGetValue(address, out var cached)) return cached;
            // Tracked (not AsNoTracking) so incremental mutations persist on SaveChanges.
            // Scoped to THIS chain so clone addresses can't collide across chains.
            var campaign = await _context.Campaigns
                .FirstOrDefaultAsync(c => c.ChainId == _chain.ChainId && c.OnChainAddress == address, ct)
                .ConfigureAwait(false);
            _campaignCache[address] = campaign;
            return campaign;
        }

        private async Task<DateTime> GetBlockTimeAsync(long block, CancellationToken ct)
        {
            if (_blockTimeCache.TryGetValue(block, out var t)) return t;
            var b = await _chain.Web3.Eth.Blocks.GetBlockWithTransactionsHashesByNumber
                .SendRequestAsync(Block(block)).ConfigureAwait(false);
            var dt = DateTimeOffset.FromUnixTimeSeconds((long)b.Timestamp.Value).UtcDateTime;
            _blockTimeCache[block] = dt;
            return dt;
        }
    }
}
