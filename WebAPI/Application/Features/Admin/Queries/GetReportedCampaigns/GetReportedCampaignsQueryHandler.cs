using Application.DTOs.Common;
using Application.DTOs.ModerationDTOs;
using Application.Mappers;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Admin.Queries.GetReportedCampaigns
{
    public class GetReportedCampaignsQueryHandler
        : IRequestHandler<GetReportedCampaignsQuery, PagedResultDto<ReportedCampaignDto>>
    {
        private readonly IUnitOfWork _uow;

        public GetReportedCampaignsQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<PagedResultDto<ReportedCampaignDto>> Handle(GetReportedCampaignsQuery request, CancellationToken ct)
        {
            ReportStatus? status = Enum.TryParse<ReportStatus>(request.Status, ignoreCase: true, out var s) ? s : null;

            var (items, total) = await _uow.Moderation.ListReportedCampaignsAsync(status, request.Page, request.PageSize, ct);

            return new PagedResultDto<ReportedCampaignDto>
            {
                Items = items.Select(c => c.ToDto()).ToList(),
                Page = request.Page < 1 ? 1 : request.Page,
                PageSize = request.PageSize is < 1 or > 100 ? 20 : request.PageSize,
                Total = total
            };
        }
    }
}
