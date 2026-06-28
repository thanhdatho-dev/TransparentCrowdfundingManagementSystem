using MediatR;

namespace Application.Features.Admin.Commands.UnsuspendCampaign
{
    /// <summary>Lift a campaign's suspension (web2 restore back to NONE). [offchain, admin, 3d]</summary>
    public record UnsuspendCampaignCommand(string Address, string AdminId) : IRequest<Unit>;
}
