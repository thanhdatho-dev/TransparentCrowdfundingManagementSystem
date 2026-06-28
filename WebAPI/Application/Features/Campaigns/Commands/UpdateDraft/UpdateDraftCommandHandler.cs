using System.Numerics;
using Application.Common;
using Application.DTOs.CampaignDTOs;
using Application.Exceptions;
using Application.Mappers;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Commands.UpdateDraft
{
    public class UpdateDraftCommandHandler : IRequestHandler<UpdateDraftCommand, CampaignDetailDto>
    {
        private readonly IUnitOfWork _uow;

        public UpdateDraftCommandHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<CampaignDetailDto> Handle(UpdateDraftCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByIdWithImagesAsync(request.Id, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            if (!string.Equals(campaign.CreatorWalletAddress, request.CreatorWallet, StringComparison.OrdinalIgnoreCase))
                throw new ForbiddenException("Bạn không phải chủ của chiến dịch này.", ErrorCodes.Forbidden);

            var category = request.Category is null ? (Domain.Enums.CampaignCategory?)null : CampaignCategoryCodes.TryParse(request.Category);
            BigInteger? target = request.FundingTarget is null ? null : BigInteger.Parse(request.FundingTarget);

            campaign.UpdateDraft(request.Title, request.Description, category, target, request.EndAt?.ToUniversalTime(), request.ChainId);
            if (request.ImageUrls is not null)
                campaign.ReplaceImages(request.ImageUrls);

            _uow.Campaigns.Update(campaign);
            await _uow.SaveChangesAsync();

            return campaign.ToDetail(DateTime.UtcNow);
        }
    }
}
