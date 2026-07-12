using Application.DTOs.Notifications;
using Application.Interfaces.Services;
using Domain.Enums;
using Domain.Events;
using MediatR;

namespace Application.Features.Notifications.EventHandlers
{
    /// <summary>#1 (web2) A campaign was approved/rejected by an admin → notify its creator.</summary>
    public class CampaignWeb2StatusChangedEventHandler : INotificationHandler<CampaignWeb2StatusChangedEvent>
    {
        private readonly INotificationService _notifications;

        public CampaignWeb2StatusChangedEventHandler(INotificationService notifications) => _notifications = notifications;

        public Task Handle(CampaignWeb2StatusChangedEvent e, CancellationToken ct)
        {
            var (title, message) = e.Status switch
            {
                CampaignWeb2Status.VERIFIED => (
                    "Chiến dịch của bạn đã được duyệt",
                    $"\"{e.Title}\" đã qua kiểm duyệt. Bạn có thể phát hành on-chain để bắt đầu gây quỹ."),
                CampaignWeb2Status.REJECTED => (
                    "Chiến dịch của bạn cần chỉnh sửa",
                    $"\"{e.Title}\" chưa được duyệt.{(string.IsNullOrWhiteSpace(e.Reason) ? "" : $" Lý do: {e.Reason}.")} Hãy chỉnh sửa và gửi lại."),
                _ => ("Cập nhật trạng thái chiến dịch", $"Trạng thái của \"{e.Title}\" đã thay đổi.")
            };

            return _notifications.NotifyAsync(
                [e.CreatorWallet],
                new NotificationContent(
                    NotificationType.CampaignStateChanged, title, message,
                    Link: $"/creator/draft/{e.CampaignId}",
                    Metadata: new { campaignId = e.CampaignId, status = e.Status.ToString() }),
                ct);
        }
    }
}
