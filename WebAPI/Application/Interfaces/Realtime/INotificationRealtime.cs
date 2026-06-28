using Application.DTOs.Notifications;

namespace Application.Interfaces.Realtime
{
    /// <summary>
    /// Pushes a new in-app notification to a single recipient (by wallet) in realtime over SignalR.
    /// Implemented in the API layer over the notification hub. Must be non-throwing.
    /// </summary>
    public interface INotificationRealtime
    {
        Task PushAsync(string wallet, NotificationDto notification, CancellationToken ct = default);
    }
}
