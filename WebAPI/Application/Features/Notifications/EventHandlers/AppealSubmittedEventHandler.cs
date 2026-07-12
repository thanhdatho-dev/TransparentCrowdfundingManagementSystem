using Application.DTOs.Notifications;
using Application.Interfaces.Services;
using Domain.Enums;
using Domain.Events;
using MediatR;

namespace Application.Features.Notifications.EventHandlers
{
    /// <summary>#10 A creator submitted an appeal → notify all admins to decide.</summary>
    public class AppealSubmittedEventHandler : INotificationHandler<AppealSubmittedEvent>
    {
        private readonly INotificationService _notifications;

        public AppealSubmittedEventHandler(INotificationService notifications) => _notifications = notifications;

        public Task Handle(AppealSubmittedEvent e, CancellationToken ct) =>
            _notifications.NotifyAdminsAsync(new NotificationContent(
                NotificationType.AppealSubmitted,
                "Có kháng nghị mới",
                $"Người tạo \"{e.CampaignTitle}\" đã gửi kháng nghị. Hãy xem xét để chấp nhận hoặc từ chối.",
                Link: $"/appeals/{e.AppealId}", // admin appeal-detail page
                Metadata: new { appealId = e.AppealId, campaignId = e.CampaignId }), ct);
    }
}
