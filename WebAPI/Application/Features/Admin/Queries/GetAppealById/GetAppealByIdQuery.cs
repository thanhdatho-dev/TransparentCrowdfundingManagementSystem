using Application.DTOs.ModerationDTOs;
using MediatR;

namespace Application.Features.Admin.Queries.GetAppealById
{
    /// <summary>A single appeal's detail (content + evidence documents + campaign context) for the
    /// admin appeal detail view. [offchain, admin, 3d]</summary>
    public record GetAppealByIdQuery(Guid Id) : IRequest<AppealDto>;
}
