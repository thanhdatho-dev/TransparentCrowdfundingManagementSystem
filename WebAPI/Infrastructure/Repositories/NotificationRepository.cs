using Domain.Entities;
using Domain.Interfaces.Repositories;
using Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class NotificationRepository(ApplicationDbContext context) : INotificationRepository
    {
        private readonly ApplicationDbContext _context = context;

        public async Task<(IReadOnlyList<Notification> Items, int Total)> ListByWalletAsync(
            string wallet, int page, int pageSize, CancellationToken ct = default)
        {
            var addr = wallet.ToLowerInvariant();
            var query = _context.Notifications.AsNoTracking()
                .Where(n => n.RecipientWallet == addr)
                .OrderByDescending(n => n.CreatedAt);

            var total = await query.CountAsync(ct).ConfigureAwait(false);
            var p = page < 1 ? 1 : page;
            var size = pageSize is < 1 or > 100 ? 20 : pageSize;
            var items = await query.Skip((p - 1) * size).Take(size).ToListAsync(ct).ConfigureAwait(false);
            return (items, total);
        }

        public Task<int> CountUnreadAsync(string wallet, CancellationToken ct = default)
        {
            var addr = wallet.ToLowerInvariant();
            return _context.Notifications.AsNoTracking()
                .CountAsync(n => n.RecipientWallet == addr && !n.IsRead, ct);
        }

        public Task<Notification?> GetForWalletAsync(Guid id, string wallet, CancellationToken ct = default)
        {
            var addr = wallet.ToLowerInvariant();
            return _context.Notifications
                .FirstOrDefaultAsync(n => n.Id == id && n.RecipientWallet == addr, ct);
        }

        public Task<int> MarkAllReadAsync(string wallet, CancellationToken ct = default)
        {
            var addr = wallet.ToLowerInvariant();
            var now = DateTime.UtcNow;
            return _context.Notifications
                .Where(n => n.RecipientWallet == addr && !n.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true).SetProperty(n => n.ReadAt, now), ct);
        }
    }
}
