using Application.DTOs.Notifications;
using Application.Interfaces.Services;
using Domain.Enums;
using Domain.Events;
using MediatR;

namespace Application.Features.Notifications.EventHandlers
{
    /// <summary>#7 A campaign was submitted for review → notify all admins.</summary>
    public class CampaignPendingReviewEventHandler : INotificationHandler<CampaignPendingReviewEvent>
    {
        private readonly INotificationService _notifications;

        public CampaignPendingReviewEventHandler(INotificationService notifications) => _notifications = notifications;

        public Task Handle(CampaignPendingReviewEvent e, CancellationToken ct) =>
            _notifications.NotifyAdminsAsync(new NotificationContent(
                NotificationType.CampaignPendingReview,
                "New campaign awaiting review",
                $"\"{e.Title}\" was submitted for approval and is waiting in the review queue.",
                Link: null,
                Metadata: new { campaignId = e.CampaignId }), ct);
    }
}
