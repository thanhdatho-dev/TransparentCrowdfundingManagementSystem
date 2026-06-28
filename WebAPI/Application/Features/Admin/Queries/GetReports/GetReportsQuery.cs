using Application.DTOs.Common;
using Application.DTOs.ModerationDTOs;
using MediatR;

namespace Application.Features.Admin.Queries.GetReports
{
    /// <summary>List complaints, optionally filtered by status and/or scoped to one campaign
    /// (the reported-campaign detail view). [offchain, admin, 3c]</summary>
    public record GetReportsQuery(string? Status, int Page, int PageSize, Guid? CampaignId = null)
        : IRequest<PagedResultDto<ReportDto>>;
}
