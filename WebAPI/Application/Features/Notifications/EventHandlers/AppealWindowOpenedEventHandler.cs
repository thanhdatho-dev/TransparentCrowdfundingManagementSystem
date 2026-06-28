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
                    "Your campaign is under review — you can appeal",
                    $"\"{e.Title}\" was reported and is under review. Submit an appeal before " +
                    $"{e.Deadline:yyyy-MM-dd HH:mm} UTC, otherwise it may be suspended and donors refunded.",
                    Link: "/creator/appeals",
                    Metadata: new { campaignId = e.CampaignId, deadline = e.Deadline }),
                ct);
    }
}
