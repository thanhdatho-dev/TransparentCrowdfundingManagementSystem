using Application.DTOs.Common;
using Application.DTOs.ModerationDTOs;
using Application.Mappers;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Admin.Queries.GetAppeals
{
    public class GetAppealsQueryHandler : IRequestHandler<GetAppealsQuery, PagedResultDto<AppealDto>>
    {
        private readonly IUnitOfWork _uow;

        public GetAppealsQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<PagedResultDto<AppealDto>> Handle(GetAppealsQuery request, CancellationToken ct)
        {
            AppealStatus? status = Enum.TryParse<AppealStatus>(request.Status, ignoreCase: true, out var s) ? s : null;
            var (items, total) = await _uow.Moderation.ListAppealsAsync(status, request.Page, request.PageSize, ct);

            return new PagedResultDto<AppealDto>
            {
                Items = items.Select(a => a.ToDto()).ToList(),
                Page = request.Page < 1 ? 1 : request.Page,
                PageSize = request.PageSize is < 1 or > 100 ? 20 : request.PageSize,
                Total = total
            };
        }
    }
}
