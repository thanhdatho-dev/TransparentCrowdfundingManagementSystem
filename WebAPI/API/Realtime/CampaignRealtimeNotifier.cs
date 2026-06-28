using API.Hubs;
using Application.DTOs.Realtime;
using Application.Interfaces.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace API.Realtime
{
    /// <summary>
    /// SignalR implementation of <see cref="IRealtimeNotifier"/>. Lives in the API layer because
    /// it needs the hub type; the indexer (Infrastructure) only sees the abstraction. Swallows
    /// transport errors so realtime failures never break indexing.
    /// </summary>
    public class CampaignRealtimeNotifier : IRealtimeNotifier
    {
        private readonly IHubContext<CampaignHub> _hub;
        private readonly ILogger<CampaignRealtimeNotifier> _logger;

        public CampaignRealtimeNotifier(IHubContext<CampaignHub> hub, ILogger<CampaignRealtimeNotifier> logger)
        {
            _hub = hub;
            _logger = logger;
        }

        public Task NotifyFundingAsync(CampaignFundingUpdate update, CancellationToken ct = default) =>
            SendAsync(update.Address, "FundingUpdated", update, ct);

        public Task NotifyVoteAsync(ProposalVoteUpdate update, CancellationToken ct = default) =>
            SendAsync(update.Address, "VoteUpdated", update, ct);

        public Task NotifyStateAsync(CampaignStateUpdate update, CancellationToken ct = default) =>
            SendAsync(update.Address, "StateUpdated", update, ct);

        private async Task SendAsync(string address, string method, object payload, CancellationToken ct)
        {
            try
            {
                await _hub.Clients.Group(CampaignHub.GroupFor(address)).SendAsync(method, payload, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Realtime push '{Method}' for {Address} failed.", method, address);
            }
        }
    }
}
