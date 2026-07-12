using Application.DTOs.Notifications;
using Application.Interfaces.Services;
using Domain.Enums;
using Domain.Events;
using MediatR;

namespace Application.Features.Notifications.EventHandlers
{
    /// <summary>#9b A campaign was auto-suspended after reports reached the 5%-of-donors threshold →
    /// notify the creator that it's hidden and can be appealed. Reuses the AppealWindowOpened type so
    /// the bell/nav already routes it to the appeals page.</summary>
    public class CampaignAutoSuspendedEventHandler : INotificationHandler<CampaignAutoSuspendedEvent>
    {
        private readonly INotificationService _notifications;

        public CampaignAutoSuspendedEventHandler(INotificationService notifications) => _notifications = notifications;

        public Task Handle(CampaignAutoSuspendedEvent e, CancellationToken ct) =>
            _notifications.NotifyAsync(
                [e.CreatorWallet],
                new NotificationContent(
                    NotificationType.AppealWindowOpened,
                    "Chiến dịch của bạn đã bị tạm ẩn — bạn có thể kháng nghị",
                    $"\"{e.Title}\" đã bị tạm ẩn do nhận nhiều báo cáo từ người ủng hộ " +
                    $"({e.ReportCount}/{e.DonorCount}). Bạn có thể gửi kháng nghị bất cứ lúc nào để yêu cầu xem xét lại.",
                    Link: "/creator/appeals",
                    Metadata: new { campaignId = e.CampaignId, reportCount = e.ReportCount, donorCount = e.DonorCount }),
                ct);
    }
}
