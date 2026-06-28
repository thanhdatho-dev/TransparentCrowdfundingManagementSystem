using Infrastructure.Blockchain.Indexing;
using Infrastructure.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Blockchain.Workers
{
    /// <summary>
    /// Periodically reconciles linked campaigns with the chain's authoritative state via view calls.
    /// Separate from the event indexer (which tails getLogs): these are eth_call reads with no
    /// block-range limit, so they're safe on the free RPC tier and self-heal any indexer drift.
    /// </summary>
    public class ChainSyncBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly Web3Options _opt;
        private readonly ILogger<ChainSyncBackgroundService> _logger;

        public ChainSyncBackgroundService(
            IServiceScopeFactory scopeFactory,
            IOptions<Web3Options> options,
            ILogger<ChainSyncBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _opt = options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (string.IsNullOrWhiteSpace(_opt.RpcUrl) || _opt.RpcUrl.Contains("REPLACE_WITH"))
            {
                _logger.LogWarning("Chain sync disabled: Web3:RpcUrl is not configured.");
                return;
            }

            var interval = TimeSpan.FromSeconds(_opt.ReconcileIntervalSeconds > 0 ? _opt.ReconcileIntervalSeconds : 60);
            _logger.LogInformation("Chain sync reconciler started (every {Interval}s).", interval.TotalSeconds);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var reconciler = scope.ServiceProvider.GetRequiredService<ChainReconciler>();
                    await reconciler.ReconcileAllAsync(stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Chain sync cycle failed; will retry.");
                }

                try { await Task.Delay(interval, stoppingToken).ConfigureAwait(false); }
                catch (OperationCanceledException) { break; }
            }

            _logger.LogInformation("Chain sync reconciler stopped.");
        }
    }
}
