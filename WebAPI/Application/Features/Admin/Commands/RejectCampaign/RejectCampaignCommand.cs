using MediatR;

namespace Application.Features.Admin.Commands.RejectCampaign
{
    /// <summary>Reject a pending campaign → REJECTED + reason. [offchain, admin, 3b]</summary>
    public record RejectCampaignCommand(Guid CampaignId, string AdminId, string Reason) : IRequest<Unit>;
}
