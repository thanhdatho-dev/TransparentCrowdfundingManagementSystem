using MediatR;

namespace Application.Features.Campaigns.Commands.LinkCampaign
{
    /// <summary>Bind a freshly published clone address (on <c>ChainId</c>) to its VERIFIED draft → PUBLISHED. [offchain, auth, creator-owns, 2b]</summary>
    public record LinkCampaignCommand(Guid DraftId, int ChainId, string CloneAddress, string CreatorWallet) : IRequest<Unit>;
}
