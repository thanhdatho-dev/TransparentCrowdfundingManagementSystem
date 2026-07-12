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
                "Có chiến dịch mới chờ duyệt",
                $"\"{e.Title}\" vừa được gửi để phê duyệt và đang chờ trong hàng đợi kiểm duyệt.",
                Link: $"/queue/{e.CampaignId}", // admin campaign-review page
                Metadata: new { campaignId = e.CampaignId }), ct);
    }
}
