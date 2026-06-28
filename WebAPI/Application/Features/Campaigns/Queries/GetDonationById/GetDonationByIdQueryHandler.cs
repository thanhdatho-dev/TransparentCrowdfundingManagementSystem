using Application.DTOs.CampaignDTOs;
using Application.Mappers;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetDonationById
{
    public class GetDonationByIdQueryHandler : IRequestHandler<GetDonationByIdQuery, DonationDto>
    {
        private readonly IUnitOfWork _uow;

        public GetDonationByIdQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<DonationDto> Handle(GetDonationByIdQuery request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            var donation = await _uow.Donations.GetByIdAsync(request.Id, ct);
            if (donation is null || donation.CampaignId != campaign.Id)
                throw new EntityNotFoundException("Không tìm thấy lượt quyên góp cho chiến dịch này.", ErrorCodes.NotFound);

            return donation.ToDto();
        }
    }
}
