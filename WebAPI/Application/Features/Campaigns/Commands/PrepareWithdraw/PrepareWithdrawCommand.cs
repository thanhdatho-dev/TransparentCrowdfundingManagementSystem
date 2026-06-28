using Application.DTOs.Blockchain;
using MediatR;

namespace Application.Features.Campaigns.Commands.PrepareWithdraw
{
    /// <summary>Build withdraw for a donor to reclaim funds pro-rata on FAIL/EXPIRED/SUSPENDED. [tx-prepare, auth, wallet]</summary>
    public record PrepareWithdrawCommand(string Address, string DonorWallet) : IRequest<PreparedTransactionDto>;
}
