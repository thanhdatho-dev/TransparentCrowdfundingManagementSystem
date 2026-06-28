using Application.DTOs.ModerationDTOs;
using Application.Mappers;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetMyAppeals
{
    public class GetMyAppealsQueryHandler : IRequestHandler<GetMyAppealsQuery, IReadOnlyList<AppealDto>>
    {
        private readonly IUnitOfWork _uow;

        public GetMyAppealsQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<IReadOnlyList<AppealDto>> Handle(GetMyAppealsQuery request, CancellationToken ct)
        {
            var appeals = await _uow.Moderation.ListAppealsByCreatorAsync(request.CreatorWallet, ct);
            return appeals.Select(a => a.ToDto()).ToList();
        }
    }
}
