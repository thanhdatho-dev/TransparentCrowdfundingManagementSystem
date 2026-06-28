using Application.DTOs.CampaignDTOs;
using Application.DTOs.Common;
using Application.Mappers;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Admin.Queries.GetPendingCampaigns
{
    public class GetPendingCampaignsQueryHandler : IRequestHandler<GetPendingCampaignsQuery, PagedResultDto<CampaignSummaryDto>>
    {
        private readonly IUnitOfWork _uow;

        public GetPendingCampaignsQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<PagedResultDto<CampaignSummaryDto>> Handle(GetPendingCampaignsQuery request, CancellationToken ct)
        {
            var status = ResolveStatus(request.Status);
            // Default newest-first; only "oldest" flips it.
            var newestFirst = !string.Equals(request.Sort, "oldest", StringComparison.OrdinalIgnoreCase);
            var (items, total) = await _uow.Campaigns.ListForReviewAsync(status, request.Page, request.PageSize, newestFirst, ct);
            var now = DateTime.UtcNow;

            return new PagedResultDto<CampaignSummaryDto>
            {
                Items = items.Select(c => c.ToSummary(now)).ToList(),
                Page = request.Page < 1 ? 1 : request.Page,
                PageSize = request.PageSize is < 1 or > 100 ? 20 : request.PageSize,
                Total = total
            };
        }

        /// <summary>"ALL" → null (all review states); a valid review state → itself; anything else
        /// (incl. null/empty/DRAFT/PUBLISHED) → PENDING, the default awaiting-review queue.</summary>
        private static CampaignWeb2Status? ResolveStatus(string? raw)
        {
            if (string.Equals(raw, "ALL", StringComparison.OrdinalIgnoreCase))
                return null;
            if (Enum.TryParse<CampaignWeb2Status>(raw, ignoreCase: true, out var s) &&
                s is CampaignWeb2Status.PENDING or CampaignWeb2Status.VERIFIED or CampaignWeb2Status.REJECTED)
                return s;
            return CampaignWeb2Status.PENDING;
        }
    }
}
