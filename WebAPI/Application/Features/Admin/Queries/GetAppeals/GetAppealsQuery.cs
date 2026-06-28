using Application.DTOs.Common;
using Application.DTOs.ModerationDTOs;
using MediatR;

namespace Application.Features.Admin.Queries.GetAppeals
{
    /// <summary>Review appeals across campaigns. Status filters by appeal state
    /// (SUBMITTED/ACCEPTED/REJECTED); null spans all. [offchain, admin, 3d]</summary>
    public record GetAppealsQuery(int Page, int PageSize, string? Status = null) : IRequest<PagedResultDto<AppealDto>>;
}
