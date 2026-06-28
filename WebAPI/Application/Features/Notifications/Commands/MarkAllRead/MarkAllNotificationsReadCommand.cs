using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Notifications.Commands.MarkAllRead
{
    /// <summary>Mark every unread notification for the caller's wallet read. Returns the count affected.</summary>
    public record MarkAllNotificationsReadCommand(string Wallet) : IRequest<int>;

    public class MarkAllNotificationsReadCommandHandler : IRequestHandler<MarkAllNotificationsReadCommand, int>
    {
        private readonly IUnitOfWork _uow;

        public MarkAllNotificationsReadCommandHandler(IUnitOfWork uow) => _uow = uow;

        // ExecuteUpdate commits directly — no SaveChanges needed.
        public Task<int> Handle(MarkAllNotificationsReadCommand request, CancellationToken ct) =>
            _uow.Notifications.MarkAllReadAsync(request.Wallet, ct);
    }
}
