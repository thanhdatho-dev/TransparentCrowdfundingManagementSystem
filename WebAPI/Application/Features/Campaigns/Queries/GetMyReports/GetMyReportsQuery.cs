using Application.DTOs.ModerationDTOs;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetMyReports
{
    /// <summary>The caller's own reports on a campaign. [offchain, auth, 1e]</summary>
    public record GetMyReportsQuery(string Address, string ReporterWallet) : IRequest<IReadOnlyList<ReportDto>>;
}
