using Application.DTOs.Notifications;
using Application.Interfaces.Services;
using Domain.Enums;
using Domain.Events;
using MediatR;

namespace Application.Features.Notifications.EventHandlers
{
    /// <summary>#11 An admin accepted/rejected an appeal → notify the creator of the outcome.</summary>
    public class AppealResolvedEventHandler : INotificationHandler<AppealResolvedEvent>
    {
        private readonly INotificationService _notifications;

        public AppealResolvedEventHandler(INotificationService notifications) => _notifications = notifications;

        public Task Handle(AppealResolvedEvent e, CancellationToken ct)
        {
            var (title, message) = e.Status == AppealStatus.ACCEPTED
                ? ("Your appeal was accepted",
                   $"Your appeal for \"{e.CampaignTitle}\" was accepted — the campaign has been restored.")
                : ("Your appeal was rejected",
                   $"Your appeal for \"{e.CampaignTitle}\" was rejected. The campaign remains under moderation and may be suspended.");

            return _notifications.NotifyAsync(
                [e.CreatorWallet],
                new NotificationContent(
                    NotificationType.AppealResolved, title, message,
                    Link: $"/creator/draft/{e.CampaignId}",
                    Metadata: new { campaignId = e.CampaignId, status = e.Status.ToString() }),
                ct);
        }
    }
}
