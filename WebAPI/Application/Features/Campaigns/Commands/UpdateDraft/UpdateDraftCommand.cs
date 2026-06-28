using Application.DTOs.CampaignDTOs;
using MediatR;

namespace Application.Features.Campaigns.Commands.UpdateDraft
{
    /// <summary>Edit a draft while DRAFT/REJECTED. Null fields are left unchanged. [offchain, auth, creator-owns, 2b]</summary>
    public record UpdateDraftCommand(
        Guid Id,
        string CreatorWallet,
        string? Title,
        string? Description,
        string? Category,
        string? FundingTarget,
        DateTime? EndAt,
        List<string>? ImageUrls,
        int? ChainId) : IRequest<CampaignDetailDto>;
}
