using Application.DTOs.ModerationDTOs;
using Application.Mappers;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetMyReports
{
    public class GetMyReportsQueryHandler : IRequestHandler<GetMyReportsQuery, IReadOnlyList<ReportDto>>
    {
        private readonly IUnitOfWork _uow;

        public GetMyReportsQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<IReadOnlyList<ReportDto>> Handle(GetMyReportsQuery request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            var reports = await _uow.Moderation.ListReportsByCampaignAndReporterAsync(campaign.Id, request.ReporterWallet, ct);

            return reports.Select(r =>
            {
                var dto = r.ToDto();
                dto.CampaignAddress = campaign.OnChainAddress;
                return dto;
            }).ToList();
        }
    }
}
