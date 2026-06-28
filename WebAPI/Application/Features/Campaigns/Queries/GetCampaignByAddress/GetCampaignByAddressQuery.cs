using Application.DTOs.CampaignDTOs;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetCampaignByAddress
{
    /// <summary>Campaign detail by clone address (cached mirror + metadata). [onchain-read, 1a/1b]</summary>
    public record GetCampaignByAddressQuery(string Address) : IRequest<CampaignDetailDto>;
}
