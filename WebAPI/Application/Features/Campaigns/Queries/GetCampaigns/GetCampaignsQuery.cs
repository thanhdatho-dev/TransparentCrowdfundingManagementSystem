using Application.DTOs.CampaignDTOs;
using Application.DTOs.Common;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetCampaigns
{
    /// <summary>Browse published campaigns, filtered by on-chain state and category. [onchain-read, 1a]</summary>
    public record GetCampaignsQuery(string? Status, string? Category, int Page, int PageSize)
        : IRequest<PagedResultDto<CampaignSummaryDto>>;
}
