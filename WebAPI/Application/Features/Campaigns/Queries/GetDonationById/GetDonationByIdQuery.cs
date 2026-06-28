using Application.DTOs.CampaignDTOs;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetDonationById
{
    /// <summary>One donation's detail (links to the donor account). [onchain-read, 1b]</summary>
    public record GetDonationByIdQuery(string Address, Guid Id) : IRequest<DonationDto>;
}
