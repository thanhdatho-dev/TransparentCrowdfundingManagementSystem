using Application.DTOs.CampaignDTOs;
using Application.Mappers;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetCampaignByAddress
{
    public class GetCampaignByAddressQueryHandler : IRequestHandler<GetCampaignByAddressQuery, CampaignDetailDto>
    {
        private readonly IUnitOfWork _uow;

        public GetCampaignByAddressQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<CampaignDetailDto> Handle(GetCampaignByAddressQuery request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetDetailByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            return campaign.ToDetail(DateTime.UtcNow);
        }
    }
}
