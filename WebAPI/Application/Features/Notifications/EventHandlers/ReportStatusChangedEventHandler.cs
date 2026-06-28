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
                ReportStatus.REVIEWING => $"An admin is now reviewing your report on \"{e.CampaignTitle}\". We'll let you know the outcome.",
                ReportStatus.RESOLVED => $"Your report on \"{e.CampaignTitle}\" has been resolved. Thank you for helping keep Cairn safe.",
                ReportStatus.REJECTED => $"After review, your report on \"{e.CampaignTitle}\" was not actioned. Thanks for flagging it.",
                _ => $"The status of your report on \"{e.CampaignTitle}\" was updated to {e.Status}."
            };

            var campaign = await _campaigns.GetByIdAsync(e.CampaignId, ct).ConfigureAwait(false);
            var link = campaign?.OnChainAddress is { } addr ? $"/campaigns/{addr}" : null;

            await _notifications.NotifyAsync(
                [e.ReporterWallet],
                new NotificationContent(
                    NotificationType.ReportStatusChanged,
                    "Update on your report",
                    message,
                    Link: link,
                    Metadata: new { reportId = e.ReportId, status = e.Status.ToString() }),
                ct).ConfigureAwait(false);
        }
    }
}
