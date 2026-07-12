using Application.DTOs.ModerationDTOs;
using Application.Mappers;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Commands.FileReport
{
    public class FileReportCommandHandler : IRequestHandler<FileReportCommand, ReportDto>
    {
        private readonly IUnitOfWork _uow;

        public FileReportCommandHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<ReportDto> Handle(FileReportCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            // One open report per donor per campaign: block a second until the prior one is resolved/rejected.
            if (await _uow.Moderation.HasActiveReportByReporterAsync(campaign.Id, request.ReporterWallet, ct))
                throw new BusinessRuleViolationException(
                    "Bạn đã báo cáo chiến dịch này và báo cáo đang được xử lý. Vui lòng chờ quản trị viên giải quyết trước khi gửi báo cáo mới.",
                    ErrorCodes.AlreadyExists);

            var report = Report.Create(campaign.Id, request.ReporterWallet, request.Reason, campaign.Title, request.Documents);
            await _uow.Moderation.AddReportAsync(report);

            campaign.MarkReported(); // NONE → REPORTED (no-op if already in a moderation state)

            // Auto-suspend + open for appeal once donor reports carry enough weight (floor / 10% / cap —
            // see Campaign.TryAutoSuspendForReports). The count query runs before SaveChanges (so it
            // excludes this filing); add 1 for it — the reporter is guaranteed a new distinct active
            // reporter by the duplicate guard above.
            if (campaign.ModerationStatus == CampaignModerationStatus.REPORTED)
            {
                var reporters = await _uow.Moderation.CountActiveReportersByCampaignAsync(campaign.Id, ct) + 1;
                var donors = await _uow.Donations.CountDistinctDonorsByCampaignAsync(campaign.Id, ct);
                campaign.TryAutoSuspendForReports(reporters, donors); // fires CampaignAutoSuspendedEvent if crossed
            }

            _uow.Campaigns.Update(campaign);
            await _uow.SaveChangesAsync(); // dispatches ReportFiledEvent (#8) + CampaignAutoSuspendedEvent (#9b) if it fired

            var dto = report.ToDto();
            dto.CampaignAddress = campaign.OnChainAddress;
            return dto;
        }
    }
}
