using Application.DTOs.Realtime;

namespace Application.Interfaces.Realtime
{
    /// <summary>
    /// Pushes live updates to subscribed clients (SignalR). Implemented in the API layer over
    /// the hub; the indexer depends only on this abstraction. Implementations must be
    /// non-throwing from the caller's perspective (fire-and-forget friendly).
    /// </summary>
    public interface IRealtimeNotifier
    {
        Task NotifyFundingAsync(CampaignFundingUpdate update, CancellationToken ct = default);
        Task NotifyVoteAsync(ProposalVoteUpdate update, CancellationToken ct = default);
        Task NotifyStateAsync(CampaignStateUpdate update, CancellationToken ct = default);
    }
}
