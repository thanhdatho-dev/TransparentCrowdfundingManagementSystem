using Application.DTOs.Blockchain;
using MediatR;

namespace Application.Features.Campaigns.Commands.PrepareExecuteProposal
{
    /// <summary>Build executeProposal once the proposal is APPROVED. [tx-prepare, auth, creator-owns, 2d]</summary>
    public record PrepareExecuteProposalCommand(string Address, string CreatorWallet) : IRequest<PreparedTransactionDto>;
}
