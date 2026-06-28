using Application.DTOs.Common;
using Application.DTOs.Notifications;
using Application.Mappers;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Notifications.Queries.GetNotifications
{
    public class GetNotificationsQueryHandler
        : IRequestHandler<GetNotificationsQuery, PagedResultDto<NotificationDto>>
    {
        private readonly IUnitOfWork _uow;

        public GetNotificationsQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<PagedResultDto<NotificationDto>> Handle(GetNotificationsQuery request, CancellationToken ct)
        {
            var (items, total) = await _uow.Notifications.ListByWalletAsync(request.Wallet, request.Page, request.PageSize, ct);
            return new PagedResultDto<NotificationDto>
            {
                Items = items.Select(n => n.ToDto()).ToList(),
                Page = request.Page < 1 ? 1 : request.Page,
                PageSize = request.PageSize is < 1 or > 100 ? 20 : request.PageSize,
                Total = total
            };
        }
    }
}
