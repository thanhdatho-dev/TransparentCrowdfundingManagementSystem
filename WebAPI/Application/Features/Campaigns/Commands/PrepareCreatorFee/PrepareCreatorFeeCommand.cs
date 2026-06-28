using Application.DTOs.Blockchain;
using MediatR;

namespace Application.Features.Campaigns.Commands.PrepareCreatorFee
{
    /// <summary>Build withdrawCreatorFee on FAIL/COMPLETED. [tx-prepare, auth, creator-owns, 2e]</summary>
    public record PrepareCreatorFeeCommand(string Address, string CreatorWallet) : IRequest<PreparedTransactionDto>;
}
