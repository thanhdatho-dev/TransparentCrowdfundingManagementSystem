using Application.DTOs.Blockchain;
using MediatR;

namespace Application.Features.Campaigns.Commands.PrepareVote
{
    /// <summary>Build castVote(isFor); checks the proposal exists + caller hasn't voted. [tx-prepare, auth, wallet, donor, 1f]</summary>
    public record PrepareVoteCommand(string Address, long OnChainProposalId, string VoterWallet, bool IsFor)
        : IRequest<PreparedTransactionDto>;
}
