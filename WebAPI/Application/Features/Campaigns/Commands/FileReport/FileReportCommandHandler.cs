using Application.DTOs.ModerationDTOs;
using Application.Mappers;
using Domain.Constants;
using Domain.Entities;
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

            var report = Report.Create(campaign.Id, request.ReporterWallet, request.Reason, campaign.Title);
            await _uow.Moderation.AddReportAsync(report);

            campaign.MarkReported(); // NONE → REPORTED (no-op if already in a moderation state)
            _uow.Campaigns.Update(campaign);
            await _uow.SaveChangesAsync(); // dispatches ReportFiledEvent → notifies admins (#8)

            var dto = report.ToDto();
            dto.CampaignAddress = campaign.OnChainAddress;
            return dto;
        }
    }
}
