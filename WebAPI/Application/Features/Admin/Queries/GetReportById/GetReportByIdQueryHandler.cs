using Application.DTOs.ModerationDTOs;
using Application.Mappers;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Admin.Queries.GetReportById
{
    public class GetReportByIdQueryHandler : IRequestHandler<GetReportByIdQuery, ReportDto>
    {
        private readonly IUnitOfWork _uow;

        public GetReportByIdQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<ReportDto> Handle(GetReportByIdQuery request, CancellationToken ct)
        {
            var report = await _uow.Moderation.GetReportByIdAsync(request.Id, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy báo cáo.", ErrorCodes.NotFound);

            return report.ToDto();
        }
    }
}
