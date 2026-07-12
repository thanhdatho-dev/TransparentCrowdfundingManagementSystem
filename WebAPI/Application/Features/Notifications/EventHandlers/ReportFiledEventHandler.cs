using Application.DTOs.Notifications;
using Application.Interfaces.Services;
using Domain.Enums;
using Domain.Events;
using MediatR;

namespace Application.Features.Notifications.EventHandlers
{
    /// <summary>#8 A donor filed a report → notify all admins.</summary>
    public class ReportFiledEventHandler : INotificationHandler<ReportFiledEvent>
    {
        private readonly INotificationService _notifications;

        public ReportFiledEventHandler(INotificationService notifications) => _notifications = notifications;

        public Task Handle(ReportFiledEvent e, CancellationToken ct) =>
            _notifications.NotifyAdminsAsync(new NotificationContent(
                NotificationType.ReportFiled,
                "Có báo cáo mới",
                $"Một người ủng hộ đã báo cáo \"{e.CampaignTitle}\": {Trim(e.Reason)}",
                Link: $"/reports/campaign/{e.CampaignId}", // admin per-campaign reports page
                Metadata: new { reportId = e.ReportId, campaignId = e.CampaignId }), ct);

        private static string Trim(string s) => s.Length <= 160 ? s : s[..157] + "…";
    }
}
