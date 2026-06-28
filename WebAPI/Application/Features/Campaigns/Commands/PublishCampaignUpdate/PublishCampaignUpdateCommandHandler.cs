using Application.DTOs.Notifications;
using Application.Exceptions;
using Application.Mappers;
using Domain.Constants;
using Domain.Entities;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Commands.PublishCampaignUpdate
{
    public class PublishCampaignUpdateCommandHandler : IRequestHandler<PublishCampaignUpdateCommand, CampaignUpdateDto>
    {
        private readonly IUnitOfWork _uow;

        public PublishCampaignUpdateCommandHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<CampaignUpdateDto> Handle(PublishCampaignUpdateCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            if (!string.Equals(campaign.CreatorWalletAddress, request.AuthorWallet, StringComparison.OrdinalIgnoreCase))
                throw new ForbiddenException("Bạn không phải chủ của chiến dịch này.", ErrorCodes.Forbidden);

            var update = CampaignUpdate.Publish(campaign.Id, request.AuthorWallet, request.Title, request.Body, campaign.Title);
            await _uow.CampaignUpdates.AddAsync(update, ct);
            await _uow.SaveChangesAsync(); // dispatches CampaignUpdatePublishedEvent → notifies donors

            return update.ToDto();
        }
    }
}
