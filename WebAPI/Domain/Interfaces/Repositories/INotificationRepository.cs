using Domain.Entities;

namespace Domain.Interfaces.Repositories
{
    public interface INotificationRepository
    {
        Task<(IReadOnlyList<Notification> Items, int Total)> ListByWalletAsync(
            string wallet, int page, int pageSize, CancellationToken ct = default);
        Task<int> CountUnreadAsync(string wallet, CancellationToken ct = default);
        Task<Notification?> GetForWalletAsync(Guid id, string wallet, CancellationToken ct = default);
        /// <summary>Mark all of a wallet's unread notifications read in one round-trip. Returns the count affected.</summary>
        Task<int> MarkAllReadAsync(string wallet, CancellationToken ct = default);
    }
}
