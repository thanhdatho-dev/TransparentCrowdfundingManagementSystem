using Application.DTOs.CampaignDTOs;
using Application.DTOs.Common;
using MediatR;

namespace Application.Features.Admin.Queries.GetPendingCampaigns
{
    /// <summary>Campaigns in the review pipeline. Status filters by web2 lifecycle state
    /// (PENDING/VERIFIED/REJECTED); null or "ALL" spans all three; default is PENDING
    /// (the awaiting-review queue). [offchain, admin, 3a]</summary>
    public record GetPendingCampaignsQuery(int Page, int PageSize, string? Status = null, string? Sort = null)
        : IRequest<PagedResultDto<CampaignSummaryDto>>;
}
