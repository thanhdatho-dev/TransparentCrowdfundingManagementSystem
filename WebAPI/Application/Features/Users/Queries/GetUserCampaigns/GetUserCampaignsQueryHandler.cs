using Application.DTOs.CampaignDTOs;
using Application.DTOs.Common;
using Application.Mappers;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using Domain.ValueObjects;
using MediatR;

namespace Application.Features.Users.Queries.GetUserCampaigns
{
    public class GetUserCampaignsQueryHandler : IRequestHandler<GetUserCampaignsQuery, PagedResultDto<CampaignSummaryDto>>
    {
        private readonly IUnitOfWork _uow;

        public GetUserCampaignsQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<PagedResultDto<CampaignSummaryDto>> Handle(GetUserCampaignsQuery request, CancellationToken ct)
        {
            if (!WalletAddress.TryCreate(request.Address, out var wallet))
                throw new BusinessRuleViolationException("Địa chỉ ví không hợp lệ.", ErrorCodes.InvalidAddress);

            // Public profile: published, non-banned campaigns only (drafts stay private — they
            // surface to the owner via /campaigns/mine). Keeps the profile list consistent with
            // what's actually navigable on-chain.
            var (items, total) = await _uow.Campaigns.ListPublishedByCreatorAsync(wallet!.Value, request.Page, request.PageSize, ct);
            var now = DateTime.UtcNow;

            return new PagedResultDto<CampaignSummaryDto>
            {
                Items = items.Select(c => c.ToSummary(now)).ToList(),
                Page = request.Page < 1 ? 1 : request.Page,
                PageSize = request.PageSize is < 1 or > 100 ? 20 : request.PageSize,
                Total = total
            };
        }
    }
}
