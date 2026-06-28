using Application.Exceptions;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Notifications.Commands.MarkRead
{
    /// <summary>Mark one notification read. Scoped to the caller's wallet so you can't read others'.</summary>
    public record MarkNotificationReadCommand(Guid Id, string Wallet) : IRequest<Unit>;

    public class MarkNotificationReadCommandHandler : IRequestHandler<MarkNotificationReadCommand, Unit>
    {
        private readonly IUnitOfWork _uow;

        public MarkNotificationReadCommandHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<Unit> Handle(MarkNotificationReadCommand request, CancellationToken ct)
        {
            var notification = await _uow.Notifications.GetForWalletAsync(request.Id, request.Wallet, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy thông báo.", ErrorCodes.NotFound);

            notification.MarkRead();
            await _uow.SaveChangesAsync();
            return Unit.Value;
        }
    }
}
