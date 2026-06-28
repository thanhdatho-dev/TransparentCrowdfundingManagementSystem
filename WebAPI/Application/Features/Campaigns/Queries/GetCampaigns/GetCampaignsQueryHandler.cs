using Application.Common;
using Application.DTOs.CampaignDTOs;
using Application.DTOs.Common;
using Application.Mappers;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetCampaigns
{
    public class GetCampaignsQueryHandler : IRequestHandler<GetCampaignsQuery, PagedResultDto<CampaignSummaryDto>>
    {
        private readonly IUnitOfWork _uow;

        public GetCampaignsQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<PagedResultDto<CampaignSummaryDto>> Handle(GetCampaignsQuery request, CancellationToken ct)
        {
            var filter = new CampaignListFilter
            {
                State = ParseState(request.Status),
                Category = CampaignCategoryCodes.TryParse(request.Category),
                Page = request.Page,
                PageSize = request.PageSize
            };

            var (items, total) = await _uow.Campaigns.ListPublishedAsync(filter, ct);
            var now = DateTime.UtcNow;

            return new PagedResultDto<CampaignSummaryDto>
            {
                Items = items.Select(c => c.ToSummary(now)).ToList(),
                Page = filter.Page < 1 ? 1 : filter.Page,
                PageSize = filter.PageSize is < 1 or > 100 ? 20 : filter.PageSize,
                Total = total
            };
        }

        private static CampaignState? ParseState(string? status) =>
            Enum.TryParse<CampaignState>(status, ignoreCase: true, out var s) ? s : null;
    }
}
