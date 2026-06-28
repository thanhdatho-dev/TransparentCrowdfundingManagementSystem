using Application.DTOs.Notifications;
using Application.Interfaces.Services;
using Domain.Enums;
using Domain.Events;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Notifications.EventHandlers
{
    /// <summary>#4 A creator published a new activity/blog update → notify the campaign's donors.</summary>
    public class CampaignUpdatePublishedEventHandler : INotificationHandler<CampaignUpdatePublishedEvent>
    {
        private readonly INotificationService _notifications;
        private readonly ICampaignRepository _campaigns;

        public CampaignUpdatePublishedEventHandler(INotificationService notifications, ICampaignRepository campaigns)
        {
            _notifications = notifications;
            _campaigns = campaigns;
        }

        public async Task Handle(CampaignUpdatePublishedEvent e, CancellationToken ct)
        {
            var campaign = await _campaigns.GetByIdAsync(e.CampaignId, ct).ConfigureAwait(false);
            var link = campaign?.OnChainAddress is { } addr ? $"/campaigns/{addr}" : null;

            await _notifications.NotifyCampaignDonorsAsync(
                e.CampaignId,
                new NotificationContent(
                    NotificationType.NewCampaignUpdate,
                    $"New update from \"{e.CampaignTitle}\"",
                    $"The creator posted: {e.UpdateTitle}",
                    Link: link,
                    Metadata: new { campaignId = e.CampaignId, updateId = e.UpdateId }),
                excludeWallet: null,
                ct).ConfigureAwait(false);
        }
    }
}
