using MediatR;

namespace Application.Features.Admin.Commands.ApproveCampaign
{
    /// <summary>Approve a pending campaign → VERIFIED. [offchain, admin, 3b]</summary>
    public record ApproveCampaignCommand(Guid CampaignId, string AdminId) : IRequest<Unit>;
}
