using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Admin.Commands.SuspendCampaign
{
    public class SuspendCampaignCommandHandler : IRequestHandler<SuspendCampaignCommand, Unit>
    {
        private readonly IUnitOfWork _uow;

        public SuspendCampaignCommandHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<Unit> Handle(SuspendCampaignCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            campaign.Suspend(request.AdminId);
            _uow.Campaigns.Update(campaign);
            await _uow.SaveChangesAsync();

            return Unit.Value;
        }
    }
}
