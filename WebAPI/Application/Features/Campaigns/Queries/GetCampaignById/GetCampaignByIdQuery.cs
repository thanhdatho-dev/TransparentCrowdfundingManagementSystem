using Application.DTOs.CampaignDTOs;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetCampaignById
{
    /// <summary>
    /// Campaign detail by id, in ANY lifecycle state (draft/pending/verified/published).
    /// Published campaigns are public; unpublished ones are visible only to their creator
    /// (<paramref name="RequestorWallet"/>) or an admin (<paramref name="IsAdmin"/>). [offchain+onchain-read, 1a/2a]
    /// </summary>
    public record GetCampaignByIdQuery(Guid Id, string? RequestorWallet, bool IsAdmin)
        : IRequest<CampaignDetailDto>;
}
