using Application.Exceptions;
using Application.Interfaces.Services;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Commands.DeleteDraft
{
    public class DeleteDraftCommandHandler : IRequestHandler<DeleteDraftCommand, Unit>
    {
        private readonly IUnitOfWork _uow;
        private readonly ITempMediaStorage _temp;

        public DeleteDraftCommandHandler(IUnitOfWork uow, ITempMediaStorage temp)
        {
            _uow = uow;
            _temp = temp;
        }

        public async Task<Unit> Handle(DeleteDraftCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByIdWithImagesAsync(request.Id, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            if (!string.Equals(campaign.CreatorWalletAddress, request.CreatorWallet, StringComparison.OrdinalIgnoreCase))
                throw new ForbiddenException("Bạn không phải chủ của chiến dịch này.", ErrorCodes.Forbidden);

            campaign.EnsureDeletable(); // only off-chain drafts may be removed

            // Free the staged temp images on disk (a deleted draft was never published, so its images
            // are still local/unpinned). DB rows go via the cascade delete below.
            foreach (var url in campaign.Images.Select(i => i.Url).Where(_temp.IsTemp))
                await _temp.DeleteAsync(url, ct);

            _uow.Campaigns.Remove(campaign);
            await _uow.SaveChangesAsync();

            return Unit.Value;
        }
    }
}
