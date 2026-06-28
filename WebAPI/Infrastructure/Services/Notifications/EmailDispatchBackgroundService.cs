using Application.Interfaces.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services.Notifications
{
    /// <summary>
    /// Drains the email queue and sends each message via <see cref="IEmailService"/> in its own scope.
    /// A failed send is logged and retried once; it never propagates (notification emails must never
    /// take down the worker or affect the business operation that queued them).
    /// </summary>
    public sealed class EmailDispatchBackgroundService : BackgroundService
    {
        private readonly EmailQueue _queue;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<EmailDispatchBackgroundService> _logger;

        public EmailDispatchBackgroundService(
            EmailQueue queue, IServiceScopeFactory scopeFactory, ILogger<EmailDispatchBackgroundService> logger)
        {
            _queue = queue;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Notification email dispatcher started.");
            await foreach (var msg in _queue.Reader.ReadAllAsync(stoppingToken).ConfigureAwait(false))
            {
                if (!await TrySendAsync(msg, stoppingToken).ConfigureAwait(false))
                {
                    await Task.Delay(2000, stoppingToken).ConfigureAwait(false);
                    await TrySendAsync(msg, stoppingToken).ConfigureAwait(false); // single retry
                }
            }
        }

        private async Task<bool> TrySendAsync(EmailMessage msg, CancellationToken ct)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var email = scope.ServiceProvider.GetRequiredService<IEmailService>();
                await email.SendAsync(msg.To, msg.Subject, msg.HtmlBody, ct).ConfigureAwait(false);
                return true;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return true; // shutting down — drop quietly
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send notification email to {To}.", msg.To);
                return false;
            }
        }
    }
}
