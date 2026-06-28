using Application.DTOs.Blockchain;
using MediatR;

namespace Application.Features.Campaigns.Commands.PrepareCreateProposal
{
    /// <summary>
    /// Build createProposal(ipfsCID, amount, endAt). Validates the amount is 5–20% of the funding
    /// target and the voting window is at least 24h. [tx-prepare, auth, creator-owns, 2c]
    /// </summary>
    public record PrepareCreateProposalCommand(
        string Address,
        string CreatorWallet,
        List<string> IpfsCids,
        string Amount,
        DateTime EndAt) : IRequest<PreparedTransactionDto>;
}
