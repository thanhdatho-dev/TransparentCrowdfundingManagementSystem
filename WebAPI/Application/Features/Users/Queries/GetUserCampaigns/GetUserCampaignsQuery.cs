using Application.DTOs.CampaignDTOs;
using Application.DTOs.Common;
using MediatR;

namespace Application.Features.Users.Queries.GetUserCampaigns
{
    /// <summary>Campaigns created by an account. [onchain-read, 1c]</summary>
    public record GetUserCampaignsQuery(string Address, int Page, int PageSize)
        : IRequest<PagedResultDto<CampaignSummaryDto>>;
}
