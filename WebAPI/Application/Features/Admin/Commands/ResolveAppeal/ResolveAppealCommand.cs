using Domain.Constants;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Admin.Commands.ResolveAppeal
{
    /// <summary>
    /// Admin decides on a creator's appeal. ACCEPT restores the campaign (clears moderation); REJECT
    /// records the decision and leaves the campaign under moderation for the admin to ban/suspend (or
    /// the worker to enforce after the deadline). Either way the creator is auto-notified (#11).
    /// [offchain, admin, 3d]
    /// </summary>
    public record ResolveAppealCommand(Guid AppealId, bool Accept, string AdminId) : IRequest<Unit>;

    public class ResolveAppealCommandHandler : IRequestHandler<ResolveAppealCommand, Unit>
    {
        private readonly IUnitOfWork _uow;

        public ResolveAppealCommandHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<Unit> Handle(ResolveAppealCommand request, CancellationToken ct)
        {
            var appeal = await _uow.Moderation.GetAppealForUpdateAsync(request.AppealId, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy kháng nghị.", ErrorCodes.NotFound);

            var campaign = await _uow.Campaigns.GetByIdAsync(appeal.CampaignId, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            var status = request.Accept ? AppealStatus.ACCEPTED : AppealStatus.REJECTED;
            appeal.Resolve(status, campaign.Title); // guards SUBMITTED; raises AppealResolvedEvent (#11)

            // Accepting clears the moderation overlay and restores public listing. Rejecting leaves the
            // campaign UNDER_APPEAL so the admin can still ban/suspend (or auto-suspend can enforce).
            if (request.Accept)
            {
                campaign.RestoreModeration(request.AdminId);
                _uow.Campaigns.Update(campaign);
            }

            await _uow.SaveChangesAsync(); // dispatches AppealResolvedEvent → notifies the creator
            return Unit.Value;
        }
    }
}
