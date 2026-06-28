using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Transactions.Commands.TrackTransaction
{
    public class TrackTransactionCommandHandler : IRequestHandler<TrackTransactionCommand, Unit>
    {
        private readonly IUnitOfWork _uow;

        public TrackTransactionCommandHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<Unit> Handle(TrackTransactionCommand request, CancellationToken ct)
        {
            // Idempotent: re-tracking the same hash is a no-op.
            var existing = await _uow.Transactions.GetByHashAsync(request.TxHash, ct);
            if (existing is not null) return Unit.Value;

            var tx = new IndexedTransaction
            {
                TxHash = request.TxHash.ToLowerInvariant(),
                Type = request.Type,
                Status = TransactionStatus.PENDING,
                FromAddress = request.FromAddress.ToLowerInvariant(),
                CampaignAddress = request.CampaignAddress?.ToLowerInvariant(),
                CreatedAt = DateTime.UtcNow
            };

            await _uow.Transactions.AddAsync(tx);
            await _uow.SaveChangesAsync();

            return Unit.Value;
        }
    }
}
