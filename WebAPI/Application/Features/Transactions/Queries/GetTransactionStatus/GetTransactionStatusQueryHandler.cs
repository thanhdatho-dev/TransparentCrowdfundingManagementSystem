using Application.DTOs.Blockchain;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Transactions.Queries.GetTransactionStatus
{
    public class GetTransactionStatusQueryHandler : IRequestHandler<GetTransactionStatusQuery, TransactionStatusDto>
    {
        private readonly IUnitOfWork _uow;

        public GetTransactionStatusQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<TransactionStatusDto> Handle(GetTransactionStatusQuery request, CancellationToken ct)
        {
            var tx = await _uow.Transactions.GetByHashAsync(request.Hash, ct)
                ?? throw new EntityNotFoundException("Giao dịch hiện không được theo dõi.", ErrorCodes.NotFound);

            return new TransactionStatusDto
            {
                TxHash = tx.TxHash,
                Type = tx.Type,
                Status = tx.Status.ToString(),
                FromAddress = tx.FromAddress,
                CampaignAddress = tx.CampaignAddress,
                BlockNumber = tx.BlockNumber,
                CreatedAt = tx.CreatedAt,
                ConfirmedAt = tx.ConfirmedAt
            };
        }
    }
}
