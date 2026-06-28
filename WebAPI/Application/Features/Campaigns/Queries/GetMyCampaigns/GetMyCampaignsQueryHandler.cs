using Application.DTOs.CampaignDTOs;
using Application.DTOs.Common;
using Application.Mappers;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetMyCampaigns
{
    public class GetMyCampaignsQueryHandler : IRequestHandler<GetMyCampaignsQuery, PagedResultDto<CampaignSummaryDto>>
    {
        private readonly IUnitOfWork _uow;

        public GetMyCampaignsQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<PagedResultDto<CampaignSummaryDto>> Handle(GetMyCampaignsQuery request, CancellationToken ct)
        {
            var (items, total) = await _uow.Campaigns.ListByCreatorAsync(request.CreatorWallet, request.Page, request.PageSize, ct);
            var now = DateTime.UtcNow;

            return new PagedResultDto<CampaignSummaryDto>
            {
                Items = items.Select(c => c.ToSummary(now)).ToList(),
                Page = request.Page < 1 ? 1 : request.Page,
                PageSize = request.PageSize is < 1 or > 100 ? 20 : request.PageSize,
                Total = total
            };
        }
    }
}
