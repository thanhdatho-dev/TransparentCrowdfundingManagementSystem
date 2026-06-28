using Application.DTOs.CampaignDTOs;
using Application.Mappers;
using Domain.Constants;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetCampaignById
{
    public class GetCampaignByIdQueryHandler : IRequestHandler<GetCampaignByIdQuery, CampaignDetailDto>
    {
        private readonly IUnitOfWork _uow;

        public GetCampaignByIdQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<CampaignDetailDto> Handle(GetCampaignByIdQuery request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByIdWithImagesAsync(request.Id, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            // Unpublished campaigns (draft/pending/rejected/verified) only exist in web2 and may hold
            // unmoderated content — restrict them to the owner or an admin. Throw NotFound (not Forbidden)
            // so we don't leak the existence of someone else's draft.
            if (campaign.Web2Status != CampaignWeb2Status.PUBLISHED)
            {
                var isOwner = request.RequestorWallet is { } w
                    && string.Equals(w, campaign.CreatorWalletAddress, StringComparison.OrdinalIgnoreCase);

                if (!isOwner && !request.IsAdmin)
                    throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);
            }

            return campaign.ToDetail(DateTime.UtcNow);
        }
    }
}
