using Domain.Constants;
using Microsoft.AspNetCore.SignalR;

namespace API.Realtime
{
    /// <summary>Identifies a SignalR connection by its (lowercased) wallet claim, so notifications
    /// addressed to a wallet reach that user's connections via <c>Clients.User(wallet)</c>.</summary>
    public class WalletUserIdProvider : IUserIdProvider
    {
        public string? GetUserId(HubConnectionContext connection) =>
            connection.User?.FindFirst(AuthConstants.WalletClaim)?.Value?.ToLowerInvariant();
    }
}
