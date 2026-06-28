using Application.DTOs.CampaignDTOs;
using Application.DTOs.Common;
using MediatR;

namespace Application.Features.Users.Queries.GetUserDonations
{
    /// <summary>Donation history of an account. [onchain-read, 1b,1c]</summary>
    public record GetUserDonationsQuery(string Address, int Page, int PageSize)
        : IRequest<PagedResultDto<DonationDto>>;
}
