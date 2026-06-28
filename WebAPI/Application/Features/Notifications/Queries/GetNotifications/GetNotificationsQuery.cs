using Application.DTOs.Common;
using Application.DTOs.Notifications;
using MediatR;

namespace Application.Features.Notifications.Queries.GetNotifications
{
    public record GetNotificationsQuery(string Wallet, int Page, int PageSize)
        : IRequest<PagedResultDto<NotificationDto>>;
}
