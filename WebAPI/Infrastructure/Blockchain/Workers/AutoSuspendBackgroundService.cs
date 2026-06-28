using Application.Interfaces.Blockchain;
using Domain.Enums;
using Infrastructure.Contexts;
using Infrastructure.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Blockchain.Workers
{
    /// <summary>
    /// Enforces the moderation timeline's last step: a campaign that has been UNDER_APPEAL past
    /// its 24h deadline with NO creator appeal gets suspended on-chain (owner-signed), which
    /// refunds donors pro-rata. Ban (web2 hide) and suspend (on-chain refund) stay separate.
    /// </summary>
    public class AutoSuspendBackgroundService : BackgroundService
    {
        private static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(5);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly Web3Options _opt;
        private readonly ILogger<AutoSuspendBackgroundService> _logger;

        public AutoSuspendBackgroundService(
            IServiceScopeFactory scopeFactory,
            IOptions<Web3Options> options,
            ILogger<AutoSuspendBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _opt = options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (string.IsNullOrWhiteSpace(_opt.OwnerPrivateKey))
            {
                _logger.LogWarning("Auto-suspend worker disabled: Web3:OwnerPrivateKey is not configured.");
                return;
            }

            _logger.LogInformation("Auto-suspend worker started (poll {Interval}m).", PollInterval.TotalMinutes);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await RunCycleAsync(stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Auto-suspend cycle failed; will retry.");
                }

                try { await Task.Delay(PollInterval, stoppingToken).ConfigureAwait(false); }
                catch (OperationCanceledException) { break; }
            }

            _logger.LogInformation("Auto-suspend worker stopped.");
        }

        private async Task RunCycleAsync(CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var owner = scope.ServiceProvider.GetRequiredService<IOwnerTransactionService>();

            var now = DateTime.UtcNow;

            // Candidates: under appeal, deadline elapsed, suspend not yet requested, linked on-chain,
            // and NOT already SUSPENDED on-chain (the indexer mirrors that → prevents re-firing).
            var candidates = await context.Campaigns
                .Where(c => c.ModerationStatus == CampaignModerationStatus.UNDER_APPEAL
                         && c.SuspensionRequestedAt == null
                         && c.AppealDeadline != null
                         && c.AppealDeadline <= now
                         && c.ChainState != CampaignState.BANNED
                         && c.OnChainAddress != null)
                .ToListAsync(ct).ConfigureAwait(false);

            if (candidates.Count == 0) return;

            // A SUBMITTED creator appeal filed WITHIN the window stops the auto-suspend (admin
            // decides instead). Resolved or late appeals must not block enforcement.
            var deadlines = candidates.ToDictionary(c => c.Id, c => c.AppealDeadline!.Value);
            var candidateIds = deadlines.Keys.ToList();
            var pendingAppeals = await context.Appeals
                .Where(a => candidateIds.Contains(a.CampaignId) && a.Status == AppealStatus.SUBMITTED)
                .Select(a => new { a.CampaignId, a.CreatedAt })
                .ToListAsync(ct).ConfigureAwait(false);
            var blockedByAppeal = pendingAppeals
                .Where(a => a.CreatedAt <= deadlines[a.CampaignId])
                .Select(a => a.CampaignId)
                .ToHashSet();

            foreach (var campaign in candidates)
            {
                if (blockedByAppeal.Contains(campaign.Id)) continue;

                try
                {
                    // Throws on a reverted tx (status 0) → leaves the marker null for retry.
                    var txHash = await owner.BanCampaignAsync(campaign.ChainId, campaign.OnChainAddress!, ct).ConfigureAwait(false);
                    campaign.MarkBanned();

                    // Persist the idempotency marker immediately and uncancellably: the gas is
                    // already spent, so a lost marker would re-fire a duplicate owner-signed ban.
                    await context.SaveChangesAsync(CancellationToken.None).ConfigureAwait(false);

                    _logger.LogInformation(
                        "Auto-banned campaign {Address} (no appeal within window). tx {Tx}",
                        campaign.OnChainAddress, txHash);
                }
                catch (Exception ex)
                {
                    // Leave SuspensionRequestedAt null so it's retried next cycle. The
                    // ChainState != SUSPENDED guard prevents retrying an already-suspended campaign.
                    _logger.LogError(ex, "Failed to auto-suspend campaign {Address}.", campaign.OnChainAddress);
                }
            }
        }
    }
}
