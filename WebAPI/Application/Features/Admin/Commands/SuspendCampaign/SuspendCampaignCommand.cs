using MediatR;

namespace Application.Features.Admin.Commands.SuspendCampaign
{
    /// <summary>Suspend a campaign — a reversible web2 hide; on-chain funds are untouched. [offchain, admin, 3d]</summary>
    public record SuspendCampaignCommand(string Address, string AdminId) : IRequest<Unit>;
}
