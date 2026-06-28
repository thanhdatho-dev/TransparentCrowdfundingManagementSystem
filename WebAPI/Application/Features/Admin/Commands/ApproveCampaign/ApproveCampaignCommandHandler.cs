using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Admin.Commands.ApproveCampaign
{
    public class ApproveCampaignCommandHandler : IRequestHandler<ApproveCampaignCommand, Unit>
    {
        private readonly IUnitOfWork _uow;

        public ApproveCampaignCommandHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<Unit> Handle(ApproveCampaignCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByIdAsync(request.CampaignId, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            campaign.Approve(request.AdminId); // PENDING → VERIFIED
            _uow.Campaigns.Update(campaign);
            await _uow.SaveChangesAsync();

            return Unit.Value;
        }
    }
}
