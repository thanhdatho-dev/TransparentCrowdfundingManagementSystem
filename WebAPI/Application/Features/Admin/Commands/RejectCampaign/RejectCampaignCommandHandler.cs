using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Admin.Commands.RejectCampaign
{
    public class RejectCampaignCommandHandler : IRequestHandler<RejectCampaignCommand, Unit>
    {
        private readonly IUnitOfWork _uow;

        public RejectCampaignCommandHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<Unit> Handle(RejectCampaignCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByIdAsync(request.CampaignId, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            campaign.Reject(request.AdminId, request.Reason); // PENDING → REJECTED
            _uow.Campaigns.Update(campaign);
            await _uow.SaveChangesAsync();

            return Unit.Value;
        }
    }
}
