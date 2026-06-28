using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Admin.Commands.OpenAppeal
{
    public class OpenAppealCommandHandler : IRequestHandler<OpenAppealCommand, Unit>
    {
        // The creator gets 24h to appeal before the auto-suspend worker steps in.
        private static readonly TimeSpan AppealWindow = TimeSpan.FromHours(24);

        private readonly IUnitOfWork _uow;

        public OpenAppealCommandHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<Unit> Handle(OpenAppealCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            campaign.OpenAppealWindow(request.AdminId, AppealWindow);
            _uow.Campaigns.Update(campaign);
            await _uow.SaveChangesAsync();

            return Unit.Value;
        }
    }
}
