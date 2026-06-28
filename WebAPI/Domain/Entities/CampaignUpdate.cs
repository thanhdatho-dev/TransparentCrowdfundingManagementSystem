using Domain.Entities.Common;
using Domain.Events;

namespace Domain.Entities
{
    /// <summary>
    /// A creator-authored activity/blog post on a campaign (progress updates, spending notes, etc).
    /// Distinct from donation/state activity — publishing one notifies the campaign's donors (#4).
    /// </summary>
    public class CampaignUpdate : BaseEntity
    {
        public Guid CampaignId { get; private set; }
        public Campaign? Campaign { get; private set; }
        public string AuthorWallet { get; private set; } = string.Empty;
        public string Title { get; private set; } = string.Empty;
        public string Body { get; private set; } = string.Empty;
        public DateTime CreatedAt { get; private set; }

        private CampaignUpdate() { } // EF

        public static CampaignUpdate Publish(Guid campaignId, string author, string title, string body, string campaignTitle)
        {
            var update = new CampaignUpdate
            {
                Id = Guid.NewGuid(),
                CampaignId = campaignId,
                AuthorWallet = author.ToLowerInvariant(),
                Title = title,
                Body = body,
                CreatedAt = DateTime.UtcNow
            };
            update.RaiseDomainEvent(new CampaignUpdatePublishedEvent(update.Id, campaignId, campaignTitle, title));
            return update;
        }
    }
}
