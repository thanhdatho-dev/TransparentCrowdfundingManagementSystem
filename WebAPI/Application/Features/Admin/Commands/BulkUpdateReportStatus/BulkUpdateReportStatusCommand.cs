using Domain.Constants;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Admin.Commands.BulkUpdateReportStatus
{
    /// <summary>
    /// Resolve a whole cluster of complaints in one action: every still-actionable (OPEN/REVIEWING)
    /// report on the campaign is moved to <paramref name="Status"/>, and each of those reporters is
    /// auto-notified (#6). Returns how many reports were updated. [offchain, admin, 3c]
    /// </summary>
    public record BulkUpdateReportStatusCommand(Guid CampaignId, ReportStatus Status) : IRequest<int>;

    public class BulkUpdateReportStatusCommandHandler : IRequestHandler<BulkUpdateReportStatusCommand, int>
    {
        private readonly IUnitOfWork _uow;

        public BulkUpdateReportStatusCommandHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<int> Handle(BulkUpdateReportStatusCommand request, CancellationToken ct)
        {
            // OPEN is the system's initial state, never a manual target — same rule as the single update.
            if (request.Status == ReportStatus.OPEN)
                throw new BusinessRuleViolationException("Trạng thái phải là Đang xử lý, Đã giải quyết hoặc Đã từ chối.", ErrorCodes.ValidationError);

            var reports = await _uow.Moderation.ListActiveReportsForUpdateByCampaignAsync(request.CampaignId, ct);
            if (reports.Count == 0) return 0;

            var title = reports[0].Campaign?.Title ?? "a campaign";
            foreach (var report in reports)
                report.UpdateStatus(request.Status, title); // raises ReportStatusChangedEvent per reporter

            await _uow.SaveChangesAsync(); // dispatches the queued events → notifies each reporter
            return reports.Count;
        }
    }
}
