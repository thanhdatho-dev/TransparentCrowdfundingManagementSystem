using Application.DTOs.Blockchain;
using MediatR;

namespace Application.Features.Admin.Commands.BanCampaign
{
    /// <summary>
    /// Owner-sign the on-chain <c>banCampaign</c> — terminal takedown that refunds donors pro-rata
    /// and forfeits the creator deposit. Consistent with the owner-signing model (the same path the
    /// auto-ban worker takes), the backend signs with the secured owner key. [admin, 3d]
    /// </summary>
    public record BanCampaignCommand(string Address) : IRequest<OwnerTxResultDto>;
}
