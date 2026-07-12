using System.Text.Json;
using Application.DTOs.Notifications;
using Application.Interfaces.Realtime;
using Application.Interfaces.Services;
using Domain.Constants;
using Domain.Entities;
using Infrastructure.Contexts;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services.Notifications
{
    /// <summary>
    /// Centralized fan-out: persist an in-app row per recipient, queue an email for those with a
    /// confirmed address (web3-only wallets are skipped, never erroring), and push realtime. Runs in
    /// its own DI scope so it's decoupled from the caller's transaction, and swallows all failures —
    /// a notification must never break the operation that triggered it. Registered as a singleton.
    /// </summary>
    public sealed class NotificationService : INotificationService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IEmailQueue _emailQueue;
        private readonly INotificationRealtime _realtime;
        private readonly ILogger<NotificationService> _logger;
        // Email deep-links resolve against the donor app by default; admin notifications resolve against
        // the admin app (its routes live on a different origin, e.g. :5174 in dev).
        private readonly string _clientBaseUrl;
        private readonly string _adminBaseUrl;

        public NotificationService(
            IServiceScopeFactory scopeFactory,
            IEmailQueue emailQueue,
            INotificationRealtime realtime,
            IConfiguration config,
            ILogger<NotificationService> logger)
        {
            _scopeFactory = scopeFactory;
            _emailQueue = emailQueue;
            _realtime = realtime;
            _logger = logger;
            _clientBaseUrl = (config["Notifications:ClientBaseUrl"] ?? "http://localhost:5173").TrimEnd('/');
            _adminBaseUrl = (config["Notifications:AdminBaseUrl"] ?? "http://localhost:5174").TrimEnd('/');
        }

        public Task NotifyAsync(IEnumerable<string> wallets, NotificationContent content, CancellationToken ct = default)
            => FanOutAsync(Normalize(wallets), content, _clientBaseUrl, isAdmin: false, ct);

        public async Task NotifyCampaignDonorsAsync(
            Guid campaignId, NotificationContent content, string? excludeWallet = null, CancellationToken ct = default)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var wallets = await db.Donations.AsNoTracking()
                    .Where(d => d.CampaignId == campaignId)
                    .Select(d => d.DonorWalletAddress)
                    .Distinct()
                    .ToListAsync(ct).ConfigureAwait(false);

                var exclude = excludeWallet?.ToLowerInvariant();
                var recipients = Normalize(wallets).Where(w => w != exclude).ToList();
                await FanOutAsync(recipients, content, _clientBaseUrl, isAdmin: false, ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Notify campaign donors failed for {CampaignId}.", campaignId);
            }
        }

        public async Task NotifyAdminsAsync(NotificationContent content, CancellationToken ct = default)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
                var admins = await users.GetUsersInRoleAsync(AuthConstants.AdminRole).ConfigureAwait(false);
                var wallets = Normalize(admins.Select(a => a.UserName).Where(n => !string.IsNullOrEmpty(n))!);
                // Admin notifications deep-link into the admin app and use the admin-specific footer.
                await FanOutAsync(wallets, content, _adminBaseUrl, isAdmin: true, ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Notify admins failed for {Type}.", content.Type);
            }
        }

        private static List<string> Normalize(IEnumerable<string> wallets) =>
            wallets.Where(w => !string.IsNullOrWhiteSpace(w))
                   .Select(w => w.ToLowerInvariant())
                   .Distinct()
                   .ToList();

        private async Task FanOutAsync(IReadOnlyList<string> wallets, NotificationContent content, string baseUrl, bool isAdmin, CancellationToken ct)
        {
            if (wallets.Count == 0) return;
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

                var metaJson = content.Metadata is null ? null : JsonSerializer.Serialize(content.Metadata);
                var rows = wallets
                    .Select(w => Notification.Create(w, content.Type, content.Title, content.Message, content.Link, metaJson))
                    .ToList();

                db.Set<Notification>().AddRange(rows);
                await db.SaveChangesAsync(ct).ConfigureAwait(false);

                // Resolve confirmed emails for this batch in one query.
                var emailByWallet = await users.Users.AsNoTracking()
                    .Where(u => wallets.Contains(u.UserName!) && u.EmailConfirmed && u.Email != null)
                    .Select(u => new { Wallet = u.UserName!, u.Email })
                    .ToDictionaryAsync(x => x.Wallet, x => x.Email!, ct).ConfigureAwait(false);

                foreach (var row in rows)
                {
                    var dto = ToDto(row);
                    await SafePushAsync(row.RecipientWallet, dto, ct).ConfigureAwait(false);

                    if (emailByWallet.TryGetValue(row.RecipientWallet, out var to))
                        _emailQueue.Enqueue(new EmailMessage(to, content.Title, EmailTemplates.Render(content, baseUrl, isAdmin)));
                    // else: web3-only wallet with no confirmed email — in-app only, no error.
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Notification fan-out failed for {Type} to {Count} recipients.",
                    content.Type, wallets.Count);
            }
        }

        private async Task SafePushAsync(string wallet, NotificationDto dto, CancellationToken ct)
        {
            try { await _realtime.PushAsync(wallet, dto, ct).ConfigureAwait(false); }
            catch (Exception ex) { _logger.LogDebugSafe(ex); }
        }

        private static NotificationDto ToDto(Notification n) => new()
        {
            Id = n.Id,
            Type = n.Type.ToString(),
            Title = n.Title,
            Message = n.Message,
            Link = n.Link,
            IsRead = n.IsRead,
            CreatedAt = n.CreatedAt
        };
    }

    internal static class LoggerExtensions
    {
        public static void LogDebugSafe(this ILogger logger, Exception ex) =>
            logger.LogDebug(ex, "Realtime notification push failed (recipient offline?).");
    }
}
