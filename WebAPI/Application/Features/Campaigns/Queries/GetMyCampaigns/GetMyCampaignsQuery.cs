using Application.DTOs.CampaignDTOs;
using Application.DTOs.Common;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetMyCampaigns
{
    /// <summary>A creator's own campaigns across every status. [offchain, auth, creator-owns, 2a]</summary>
    public record GetMyCampaignsQuery(string CreatorWallet, int Page, int PageSize)
        : IRequest<PagedResultDto<CampaignSummaryDto>>;
}
