using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace API.Hubs
{
    /// <summary>
    /// Per-user realtime channel for in-app notifications. Authenticated: the connection's identity
    /// is the wallet claim (see <see cref="API.Realtime.WalletUserIdProvider"/>), so the server pushes
    /// to a recipient with <c>Clients.User(wallet)</c> — no manual group management. Clients listen
    /// for the <c>ReceiveNotification</c> event.
    /// </summary>
    [Authorize]
    public class NotificationHub : Hub
    {
    }
}
