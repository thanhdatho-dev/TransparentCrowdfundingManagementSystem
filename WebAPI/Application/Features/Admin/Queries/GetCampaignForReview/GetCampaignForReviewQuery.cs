using Application.DTOs.CampaignDTOs;
using MediatR;

namespace Application.Features.Admin.Queries.GetCampaignForReview
{
    /// <summary>Full review detail of any campaign by id (metadata, creator, verification). [offchain, admin, 3a]</summary>
    public record GetCampaignForReviewQuery(Guid Id) : IRequest<CampaignDetailDto>;
}
