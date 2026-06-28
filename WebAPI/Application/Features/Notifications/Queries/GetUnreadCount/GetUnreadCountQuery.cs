using MediatR;

namespace Application.Features.Notifications.Queries.GetUnreadCount
{
    public record GetUnreadCountQuery(string Wallet) : IRequest<int>;

    public class GetUnreadCountQueryHandler : IRequestHandler<GetUnreadCountQuery, int>
    {
        private readonly Domain.Interfaces.Repositories.IUnitOfWork _uow;

        public GetUnreadCountQueryHandler(Domain.Interfaces.Repositories.IUnitOfWork uow) => _uow = uow;

        public Task<int> Handle(GetUnreadCountQuery request, CancellationToken ct) =>
            _uow.Notifications.CountUnreadAsync(request.Wallet, ct);
    }
}
