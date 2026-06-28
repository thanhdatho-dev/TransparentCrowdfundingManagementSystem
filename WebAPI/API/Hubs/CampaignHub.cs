using System.Text.RegularExpressions;
using Microsoft.AspNetCore.SignalR;

namespace API.Hubs
{
    /// <summary>
    /// Realtime channel for campaign pages. Clients subscribe to a campaign's group to receive
    /// live funding-bar / vote-tally / state updates pushed by the indexer. Anonymous by design:
    /// the payloads carry only public on-chain data. Subscribe validates the address so a
    /// connection can't fan out into arbitrary groups.
    /// </summary>
    public partial class CampaignHub : Hub
    {
        [GeneratedRegex("^0x[a-fA-F0-9]{40}$")]
        private static partial Regex EthAddressRegex();

        public static string GroupFor(string campaignAddress) => $"campaign:{campaignAddress.ToLowerInvariant()}";

        public Task Subscribe(string campaignAddress)
        {
            if (!EthAddressRegex().IsMatch(campaignAddress))
                throw new HubException("Invalid campaign address.");
            return Groups.AddToGroupAsync(Context.ConnectionId, GroupFor(campaignAddress));
        }

        public Task Unsubscribe(string campaignAddress)
        {
            if (!EthAddressRegex().IsMatch(campaignAddress))
                return Task.CompletedTask;
            return Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupFor(campaignAddress));
        }
    }
}
