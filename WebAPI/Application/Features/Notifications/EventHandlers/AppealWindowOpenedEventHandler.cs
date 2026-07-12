using Application.DTOs.Notifications;
using Application.Interfaces.Services;
using Domain.Enums;
using Domain.Events;
using MediatR;

namespace Application.Features.Notifications.EventHandlers
{
    /// <summary>#9 An admin opened a 24h appeal window → notify the creator so they can respond in time.</summary>
    public class AppealWindowOpenedEventHandler : INotificationHandler<AppealWindowOpenedEvent>
    {
        private readonly INotificationService _notifications;

        public AppealWindowOpenedEventHandler(INotificationService notifications) => _notifications = notifications;

        public Task Handle(AppealWindowOpenedEvent e, CancellationToken ct) =>
            _notifications.NotifyAsync(
                [e.CreatorWallet],
                new NotificationContent(
                    NotificationType.AppealWindowOpened,
                    "Chiến dịch của bạn đang bị kiểm duyệt — bạn có thể kháng nghị",
                    $"\"{e.Title}\" đã bị báo cáo và đang được xem xét. Hãy gửi kháng nghị trước " +
                    $"{e.Deadline:dd/MM/yyyy HH:mm} UTC, nếu không chiến dịch có thể bị tạm ẩn và hoàn tiền cho người ủng hộ.",
                    Link: "/creator/appeals",
                    Metadata: new { campaignId = e.CampaignId, deadline = e.Deadline }),
                ct);
    }
}
