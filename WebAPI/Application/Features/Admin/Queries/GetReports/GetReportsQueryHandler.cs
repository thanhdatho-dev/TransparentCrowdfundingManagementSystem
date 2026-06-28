using Application.DTOs.Common;
using Application.DTOs.ModerationDTOs;
using Application.Mappers;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Admin.Queries.GetReports
{
    public class GetReportsQueryHandler : IRequestHandler<GetReportsQuery, PagedResultDto<ReportDto>>
    {
        private readonly IUnitOfWork _uow;

        public GetReportsQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<PagedResultDto<ReportDto>> Handle(GetReportsQuery request, CancellationToken ct)
        {
            ReportStatus? status = Enum.TryParse<ReportStatus>(request.Status, ignoreCase: true, out var s) ? s : null;

            var (items, total) = await _uow.Moderation.ListReportsAsync(status, request.CampaignId, request.Page, request.PageSize, ct);

            return new PagedResultDto<ReportDto>
            {
                Items = items.Select(r => r.ToDto()).ToList(),
                Page = request.Page < 1 ? 1 : request.Page,
                PageSize = request.PageSize is < 1 or > 100 ? 20 : request.PageSize,
                Total = total
            };
        }
    }
}
