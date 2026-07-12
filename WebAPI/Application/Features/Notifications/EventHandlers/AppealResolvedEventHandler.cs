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
                ? ("Kháng nghị của bạn đã được chấp nhận",
                   $"Kháng nghị cho \"{e.CampaignTitle}\" đã được chấp nhận — chiến dịch đã được khôi phục.")
                : ("Kháng nghị của bạn đã bị từ chối",
                   $"Kháng nghị cho \"{e.CampaignTitle}\" đã bị từ chối. Chiến dịch vẫn trong diện kiểm duyệt và có thể bị tạm ẩn.");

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
