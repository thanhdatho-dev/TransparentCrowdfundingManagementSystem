using Application.DTOs.Common;
using Application.DTOs.Notifications;
using Application.Exceptions;
using Application.Mappers;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetCampaignUpdates
{
    /// <summary>Public list of a campaign's activity/blog updates, newest first.</summary>
    public record GetCampaignUpdatesQuery(string Address, int Page, int PageSize)
        : IRequest<PagedResultDto<CampaignUpdateDto>>;

    public class GetCampaignUpdatesQueryHandler
        : IRequestHandler<GetCampaignUpdatesQuery, PagedResultDto<CampaignUpdateDto>>
    {
        private readonly IUnitOfWork _uow;

        public GetCampaignUpdatesQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<PagedResultDto<CampaignUpdateDto>> Handle(GetCampaignUpdatesQuery request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            var (items, total) = await _uow.CampaignUpdates.ListByCampaignAsync(campaign.Id, request.Page, request.PageSize, ct);
            return new PagedResultDto<CampaignUpdateDto>
            {
                Items = items.Select(u => u.ToDto()).ToList(),
                Page = request.Page < 1 ? 1 : request.Page,
                PageSize = request.PageSize is < 1 or > 100 ? 20 : request.PageSize,
                Total = total
            };
        }
    }
}
