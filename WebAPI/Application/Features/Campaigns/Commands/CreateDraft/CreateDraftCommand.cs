using Application.DTOs.CampaignDTOs;
using MediatR;

namespace Application.Features.Campaigns.Commands.CreateDraft
{
    /// <summary>Create a campaign draft. [offchain, auth, creator-owns, 2b]</summary>
    public record CreateDraftCommand(
        string CreatorWallet,
        string Title,
        string Description,
        string Category,
        string FundingTarget,
        DateTime EndAt,
        List<string> ImageUrls,
        int ChainId) : IRequest<CampaignDetailDto>;
}
