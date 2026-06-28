using Application.DTOs.ModerationDTOs;
using MediatR;

namespace Application.Features.Admin.Queries.GetReportById
{
    /// <summary>Complaint detail (reporter, reason, campaign). [offchain, admin, 3c]</summary>
    public record GetReportByIdQuery(Guid Id) : IRequest<ReportDto>;
}
