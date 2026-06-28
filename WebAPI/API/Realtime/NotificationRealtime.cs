using API.Hubs;
using Application.DTOs.Notifications;
using Application.Interfaces.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace API.Realtime
{
    /// <summary>SignalR implementation of <see cref="INotificationRealtime"/>. Pushes to the
    /// recipient's connections (keyed by wallet). Swallows transport errors — realtime is best-effort
    /// on top of the persisted notification.</summary>
    public class NotificationRealtime : INotificationRealtime
    {
        private readonly IHubContext<NotificationHub> _hub;
        private readonly ILogger<NotificationRealtime> _logger;

        public NotificationRealtime(IHubContext<NotificationHub> hub, ILogger<NotificationRealtime> logger)
        {
            _hub = hub;
            _logger = logger;
        }

        public async Task PushAsync(string wallet, NotificationDto notification, CancellationToken ct = default)
        {
            try
            {
                await _hub.Clients.User(wallet.ToLowerInvariant())
                    .SendAsync("ReceiveNotification", notification, ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Realtime notification push to {Wallet} failed.", wallet);
            }
        }
    }
}
