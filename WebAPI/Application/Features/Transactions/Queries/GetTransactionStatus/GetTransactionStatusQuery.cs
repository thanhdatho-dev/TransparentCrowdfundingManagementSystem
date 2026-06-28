using Application.DTOs.Blockchain;
using MediatR;

namespace Application.Features.Transactions.Queries.GetTransactionStatus
{
    /// <summary>Tracked status of a submitted transaction. [onchain-read, 1d]</summary>
    public record GetTransactionStatusQuery(string Hash) : IRequest<TransactionStatusDto>;
}
