using Application.Exceptions;
using Domain.Constants;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Admin.Commands.UpdateReportStatus
{
    /// <summary>Admin moves a report through its handling states; the reporter is auto-notified (#6).</summary>
    public record UpdateReportStatusCommand(Guid ReportId, ReportStatus Status) : IRequest<Unit>;

    public class UpdateReportStatusCommandHandler : IRequestHandler<UpdateReportStatusCommand, Unit>
    {
        private readonly IUnitOfWork _uow;

        public UpdateReportStatusCommandHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<Unit> Handle(UpdateReportStatusCommand request, CancellationToken ct)
        {
            // Admins drive the workflow forward; OPEN is the system's initial state, not a manual target.
            if (request.Status == ReportStatus.OPEN)
                throw new BusinessRuleViolationException("Trạng thái phải là Đang xử lý, Đã giải quyết hoặc Đã từ chối.", ErrorCodes.ValidationError);

            var report = await _uow.Moderation.GetReportForUpdateAsync(request.ReportId, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy báo cáo.", ErrorCodes.NotFound);

            var campaign = await _uow.Campaigns.GetByIdAsync(report.CampaignId, ct);
            report.UpdateStatus(request.Status, campaign?.Title ?? "a campaign");

            await _uow.SaveChangesAsync(); // dispatches ReportStatusChangedEvent → notifies the reporter
            return Unit.Value;
        }
    }
}
