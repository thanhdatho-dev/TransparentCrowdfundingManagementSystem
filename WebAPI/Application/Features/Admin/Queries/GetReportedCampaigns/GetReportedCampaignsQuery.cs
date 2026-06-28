using Application.DTOs.Common;
using Application.DTOs.ModerationDTOs;
using MediatR;

namespace Application.Features.Admin.Queries.GetReportedCampaigns
{
    /// <summary>Reports rolled up per campaign — the admin triage list. Optional status filter
    /// selects which campaigns surface. [offchain, admin, 3c]</summary>
    public record GetReportedCampaignsQuery(string? Status, int Page, int PageSize)
        : IRequest<PagedResultDto<ReportedCampaignDto>>;
}
