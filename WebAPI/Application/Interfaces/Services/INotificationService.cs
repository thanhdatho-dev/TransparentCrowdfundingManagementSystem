using Application.DTOs.Notifications;

namespace Application.Interfaces.Services
{
    /// <summary>
    /// The single sink for all notifications. Persists an in-app row per recipient, sends an email
    /// to recipients who have a confirmed address (skipped silently otherwise), and pushes realtime.
    /// Recipients are identified by wallet. Implementations MUST NOT throw to the caller — a
    /// notification is a side-effect and must never fail the business operation that triggered it.
    /// </summary>
    public interface INotificationService
    {
        /// <summary>Notify an explicit set of wallets (deduplicated, case-insensitive).</summary>
        Task NotifyAsync(IEnumerable<string> wallets, NotificationContent content, CancellationToken ct = default);

        /// <summary>Notify every distinct donor of a campaign, optionally excluding one wallet
        /// (e.g. the actor who caused the event, to avoid self-notifying).</summary>
        Task NotifyCampaignDonorsAsync(Guid campaignId, NotificationContent content, string? excludeWallet = null, CancellationToken ct = default);

        /// <summary>Notify every admin (users in the Admin role).</summary>
        Task NotifyAdminsAsync(NotificationContent content, CancellationToken ct = default);
    }
}
