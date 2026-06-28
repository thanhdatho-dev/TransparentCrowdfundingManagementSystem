using Application.DTOs.CampaignDTOs;
using Application.DTOs.Common;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetCampaignDonations
{
    /// <summary>Donation activity for a campaign. [onchain-read, 1b]</summary>
    public record GetCampaignDonationsQuery(string Address, int Page, int PageSize)
        : IRequest<PagedResultDto<DonationDto>>;
}
