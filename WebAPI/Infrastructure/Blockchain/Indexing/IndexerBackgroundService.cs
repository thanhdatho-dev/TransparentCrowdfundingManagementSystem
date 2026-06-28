using Application.Interfaces.Realtime;
using Application.Interfaces.Services;
using Infrastructure.Contexts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Blockchain.Indexing
{
    /// <summary>
    /// Polls EVERY configured chain on an interval, tailing confirmed blocks into ONE SQL DB and
    /// advancing a per-chain block-progress cursor (<c>crowdfunding-main:{chainId}</c>). One fresh
    /// DI scope (and DbContext) per chain per cycle, so a chain's failure can't leak into another.
    /// </summary>
    public class IndexerBackgroundService : BackgroundService
    {
        private const string ProcessorKey = "crowdfunding-main";
        private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(15);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IChainRegistry _registry;
        private readonly ILogger<IndexerBackgroundService> _logger;

        public IndexerBackgroundService(
            IServiceScopeFactory scopeFactory,
            IChainRegistry registry,
            ILogger<IndexerBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _registry = registry;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (_registry.Chains.Count == 0)
            {
                _logger.LogWarning("Indexer disabled: no chains configured under Web3:Chains.");
                return;
            }

            _logger.LogInformation("Campaign indexer started for {Count} chain(s): {Chains} (poll {Interval}s).",
                _registry.Chains.Count, string.Join(", ", _registry.Chains.Select(c => c.ChainId)),
                PollInterval.TotalSeconds);

            while (!stoppingToken.IsCancellationRequested)
            {
                foreach (var chain in _registry.Chains)
                {
                    if (stoppingToken.IsCancellationRequested) break;
                    try
                    {
                        await RunCycleAsync(chain, stoppingToken).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        // One chain's failure (RPC blip, etc.) must not stop the others; the cursor
                        // isn't advanced so its window is retried next cycle.
                        _logger.LogError(ex, "Indexer cycle failed for chain {Chain}; will retry.", chain.ChainId);
                    }
                }

                try { await Task.Delay(PollInterval, stoppingToken).ConfigureAwait(false); }
                catch (OperationCanceledException) { break; }
            }

            _logger.LogInformation("Campaign indexer stopped.");
        }

        private async Task RunCycleAsync(ChainContext chain, CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var sp = scope.ServiceProvider;
            var progress = sp.GetRequiredService<IndexerProgressStore>();
            var indexer = new CampaignEventIndexer(
                sp.GetRequiredService<ApplicationDbContext>(),
                chain,
                sp.GetRequiredService<ILogger<CampaignEventIndexer>>(),
                sp.GetRequiredService<IRealtimeNotifier>(),
                sp.GetRequiredService<INotificationService>());

            var key = $"{ProcessorKey}:{chain.ChainId}";
            var lastProcessed = await progress.GetLastProcessedBlockAsync(key, ct).ConfigureAwait(false);
            var fromBlock = (lastProcessed + 1) ?? chain.Options.StartBlock;

            var toBlock = await indexer.GetLatestConfirmedBlockAsync().ConfigureAwait(false);
            if (toBlock < fromBlock) return; // nothing new past the confirmation lag

            // Cap each cycle's window to the provider's eth_getLogs limit (Alchemy free tier = 10).
            var maxRange = chain.Options.MaxBlockRange > 0 ? chain.Options.MaxBlockRange : 10;
            toBlock = Math.Min(toBlock, fromBlock + maxRange - 1);

            await indexer.ProcessRangeAsync(fromBlock, toBlock, ct).ConfigureAwait(false);
            await progress.SaveProgressAsync(key, toBlock, DateTime.UtcNow, ct).ConfigureAwait(false);

            _logger.LogInformation("Indexed chain {Chain} blocks {From}–{To}.", chain.ChainId, fromBlock, toBlock);
        }
    }
}
