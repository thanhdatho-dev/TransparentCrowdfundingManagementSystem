using Domain.Entities.Common;
using Domain.Enums;

namespace Domain.Entities
{
    /// <summary>
    /// An in-app notification for a single recipient. Recipients are identified by wallet (the
    /// platform's universal identity) so web3-only donors — who may have no account/email — still
    /// accumulate notifications they see on their next sign-in.
    /// </summary>
    public class Notification : BaseEntity
    {
        public string RecipientWallet { get; private set; } = string.Empty;
        public NotificationType Type { get; private set; }
        public string Title { get; private set; } = string.Empty;
        public string Message { get; private set; } = string.Empty;
        /// <summary>Optional JSON payload (ids/addresses) for the client to act on. Nullable.</summary>
        public string? MetadataJson { get; private set; }
        /// <summary>Deep link (relative path) the client navigates to when the notification is clicked.</summary>
        public string? Link { get; private set; }
        public bool IsRead { get; private set; }
        public DateTime CreatedAt { get; private set; }
        public DateTime? ReadAt { get; private set; }

        private Notification() { } // EF

        public static Notification Create(
            string recipientWallet, NotificationType type, string title, string message,
            string? link = null, string? metadataJson = null)
            => new()
            {
                RecipientWallet = recipientWallet.ToLowerInvariant(),
                Type = type,
                Title = title,
                Message = message,
                Link = link,
                MetadataJson = metadataJson,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

        public void MarkRead()
        {
            if (IsRead) return;
            IsRead = true;
            ReadAt = DateTime.UtcNow;
        }
    }
}
