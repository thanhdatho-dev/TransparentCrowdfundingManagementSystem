using Application.DTOs.CampaignDTOs;
using Application.DTOs.Common;
using Application.Mappers;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetCampaignDonations
{
    public class GetCampaignDonationsQueryHandler : IRequestHandler<GetCampaignDonationsQuery, PagedResultDto<DonationDto>>
    {
        private readonly IUnitOfWork _uow;

        public GetCampaignDonationsQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<PagedResultDto<DonationDto>> Handle(GetCampaignDonationsQuery request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            var (items, total) = await _uow.Donations.ListByCampaignAsync(campaign.Id, request.Page, request.PageSize, ct);

            return new PagedResultDto<DonationDto>
            {
                Items = items.Select(d => d.ToDto()).ToList(),
                Page = request.Page < 1 ? 1 : request.Page,
                PageSize = request.PageSize is < 1 or > 100 ? 20 : request.PageSize,
                Total = total
            };
        }
    }
}
