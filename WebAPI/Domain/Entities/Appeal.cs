using System.Text.Json;
using Domain.Constants;
using Domain.Entities.Common;
using Domain.Enums;
using Domain.Events;
using Domain.Exceptions.DomainExceptions;

namespace Domain.Entities
{
    /// <summary>A creator's appeal against a report, submitted inside the 24h appeal window.</summary>
    public class Appeal : BaseEntity
    {
        public Guid CampaignId { get; private set; }
        public Campaign? Campaign { get; private set; }
        public string CreatorWalletAddress { get; private set; } = string.Empty;
        public string Content { get; private set; } = string.Empty;
        /// <summary>JSON array of supporting-document URLs/CIDs (evidence). Defaults to "[]".</summary>
        public string DocumentsJson { get; private set; } = "[]";
        public AppealStatus Status { get; private set; }
        public DateTime CreatedAt { get; private set; }

        private Appeal() { } // EF

        public static Appeal Create(Guid campaignId, string creator, string content,
            IReadOnlyList<string>? documents, string campaignTitle)
        {
            var appeal = new Appeal
            {
                Id = Guid.NewGuid(),
                CampaignId = campaignId,
                CreatorWalletAddress = creator.ToLowerInvariant(),
                Content = content,
                DocumentsJson = JsonSerializer.Serialize(documents ?? Array.Empty<string>()),
                Status = AppealStatus.SUBMITTED,
                CreatedAt = DateTime.UtcNow
            };
            // #10 → admins: a creator submitted an appeal to review.
            appeal.RaiseDomainEvent(new AppealSubmittedEvent(
                appeal.Id, campaignId, campaignTitle, appeal.CreatorWalletAddress));
            return appeal;
        }

        /// <summary>Admin decides on the appeal. Only a SUBMITTED appeal can be resolved, and only to
        /// ACCEPTED or REJECTED. Fires the templated creator notification (#11).</summary>
        public void Resolve(AppealStatus status, string campaignTitle)
        {
            if (Status != AppealStatus.SUBMITTED)
                throw new BusinessRuleViolationException(
                    "Chỉ kháng nghị đã gửi mới có thể được xử lý.", ErrorCodes.InvalidCampaignStatus);
            if (status is not (AppealStatus.ACCEPTED or AppealStatus.REJECTED))
                throw new BusinessRuleViolationException(
                    "Kết quả xử lý phải là chấp nhận hoặc từ chối.", ErrorCodes.ValidationError);

            Status = status;
            RaiseDomainEvent(new AppealResolvedEvent(
                Id, CampaignId, campaignTitle, CreatorWalletAddress, status));
        }
    }
}
