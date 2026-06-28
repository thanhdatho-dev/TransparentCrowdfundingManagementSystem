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
                    "Your campaign was approved",
                    $"\"{e.Title}\" passed review. You can now publish it on-chain to start fundraising."),
                CampaignWeb2Status.REJECTED => (
                    "Your campaign needs changes",
                    $"\"{e.Title}\" was not approved.{(string.IsNullOrWhiteSpace(e.Reason) ? "" : $" Reason: {e.Reason}.")} Edit it and resubmit."),
                _ => ($"Campaign status updated", $"\"{e.Title}\" status changed to {e.Status}.")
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
