using System.Numerics;
using Application.Common;
using Application.DTOs.CampaignDTOs;
using Application.Mappers;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Commands.CreateDraft
{
    public class CreateDraftCommandHandler : IRequestHandler<CreateDraftCommand, CampaignDetailDto>
    {
        private readonly IUnitOfWork _uow;

        public CreateDraftCommandHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<CampaignDetailDto> Handle(CreateDraftCommand request, CancellationToken ct)
        {
            var category = CampaignCategoryCodes.TryParse(request.Category)!.Value; // validated
            var target = BigInteger.Parse(request.FundingTarget);

            var campaign = Campaign.CreateDraft(
                request.CreatorWallet, request.Title, request.Description, category, target, request.EndAt.ToUniversalTime(), request.ChainId);

            if (request.ImageUrls.Count > 0)
                campaign.ReplaceImages(request.ImageUrls);

            await _uow.Campaigns.AddAsync(campaign);
            await _uow.SaveChangesAsync();

            return campaign.ToDetail(DateTime.UtcNow);
        }
    }
}
