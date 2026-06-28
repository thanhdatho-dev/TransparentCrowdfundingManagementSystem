using Application.DTOs.Blockchain;
using MediatR;

namespace Application.Features.Campaigns.Commands.PrepareSyncState
{
    /// <summary>Build syncState to resolve a stale proposal/campaign. Any authenticated caller. [tx-prepare, auth, 2e]</summary>
    public record PrepareSyncStateCommand(string Address) : IRequest<PreparedTransactionDto>;
}
