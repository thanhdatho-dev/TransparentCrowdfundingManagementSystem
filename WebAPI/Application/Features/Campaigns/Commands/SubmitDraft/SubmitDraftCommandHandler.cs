using Application.Exceptions;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Commands.SubmitDraft
{
    public class SubmitDraftCommandHandler : IRequestHandler<SubmitDraftCommand, Unit>
    {
        private readonly IUnitOfWork _uow;

        public SubmitDraftCommandHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<Unit> Handle(SubmitDraftCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByIdAsync(request.Id, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            if (!string.Equals(campaign.CreatorWalletAddress, request.CreatorWallet, StringComparison.OrdinalIgnoreCase))
                throw new ForbiddenException("Bạn không phải chủ của chiến dịch này.", ErrorCodes.Forbidden);

            campaign.Submit(); // DRAFT/REJECTED → PENDING
            _uow.Campaigns.Update(campaign);
            await _uow.SaveChangesAsync();

            return Unit.Value;
        }
    }
}
