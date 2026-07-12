using Application.DTOs.Notifications;
using Application.Interfaces.Services;
using Domain.Enums;
using Domain.Events;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Notifications.EventHandlers
{
    /// <summary>#6 An admin updated a report's status → send the reporter an automatic, per-status
    /// templated notification. No manual admin message needed.</summary>
    public class ReportStatusChangedEventHandler : INotificationHandler<ReportStatusChangedEvent>
    {
        private readonly INotificationService _notifications;
        private readonly ICampaignRepository _campaigns;

        public ReportStatusChangedEventHandler(INotificationService notifications, ICampaignRepository campaigns)
        {
            _notifications = notifications;
            _campaigns = campaigns;
        }

        public async Task Handle(ReportStatusChangedEvent e, CancellationToken ct)
        {
            var message = e.Status switch
            {
                ReportStatus.REVIEWING => $"Quản trị viên đang xem xét báo cáo của bạn về \"{e.CampaignTitle}\". Chúng tôi sẽ thông báo kết quả.",
                ReportStatus.RESOLVED => $"Báo cáo của bạn về \"{e.CampaignTitle}\" đã được xử lý. Cảm ơn bạn đã góp phần giữ Cairn an toàn.",
                ReportStatus.REJECTED => $"Sau khi xem xét, báo cáo của bạn về \"{e.CampaignTitle}\" không được xử lý. Cảm ơn bạn đã phản ánh.",
                _ => $"Trạng thái báo cáo của bạn về \"{e.CampaignTitle}\" đã được cập nhật."
            };

            var campaign = await _campaigns.GetByIdAsync(e.CampaignId, ct).ConfigureAwait(false);
            var link = campaign?.OnChainAddress is { } addr ? $"/campaigns/{addr}" : null;

            await _notifications.NotifyAsync(
                [e.ReporterWallet],
                new NotificationContent(
                    NotificationType.ReportStatusChanged,
                    "Cập nhật về báo cáo của bạn",
                    message,
                    Link: link,
                    Metadata: new { reportId = e.ReportId, status = e.Status.ToString() }),
                ct).ConfigureAwait(false);
        }
    }
}
