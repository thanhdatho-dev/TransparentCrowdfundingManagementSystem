using Application.DTOs.CampaignDTOs;
using Application.Mappers;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Admin.Queries.GetCampaignForReview
{
    public class GetCampaignForReviewQueryHandler : IRequestHandler<GetCampaignForReviewQuery, CampaignDetailDto>
    {
        private readonly IUnitOfWork _uow;

        public GetCampaignForReviewQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<CampaignDetailDto> Handle(GetCampaignForReviewQuery request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByIdWithImagesAsync(request.Id, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            return campaign.ToDetail(DateTime.UtcNow);
        }
    }
}
