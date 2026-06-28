using Application.DTOs.ModerationDTOs;
using Application.Mappers;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Admin.Queries.GetAppealById
{
    public class GetAppealByIdQueryHandler : IRequestHandler<GetAppealByIdQuery, AppealDto>
    {
        private readonly IUnitOfWork _uow;

        public GetAppealByIdQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<AppealDto> Handle(GetAppealByIdQuery request, CancellationToken ct)
        {
            var appeal = await _uow.Moderation.GetAppealByIdAsync(request.Id, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy kháng nghị.", ErrorCodes.NotFound);

            return appeal.ToDto();
        }
    }
}
