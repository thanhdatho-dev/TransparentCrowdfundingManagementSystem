using Application.DTOs.CampaignDTOs;
using Application.DTOs.Common;
using Application.Mappers;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using Domain.ValueObjects;
using MediatR;

namespace Application.Features.Users.Queries.GetUserDonations
{
    public class GetUserDonationsQueryHandler : IRequestHandler<GetUserDonationsQuery, PagedResultDto<DonationDto>>
    {
        private readonly IUnitOfWork _uow;

        public GetUserDonationsQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<PagedResultDto<DonationDto>> Handle(GetUserDonationsQuery request, CancellationToken ct)
        {
            if (!WalletAddress.TryCreate(request.Address, out var wallet))
                throw new BusinessRuleViolationException("Địa chỉ ví không hợp lệ.", ErrorCodes.InvalidAddress);

            var (items, total) = await _uow.Donations.ListByDonorAsync(wallet!.Value, request.Page, request.PageSize, ct);

            // Donations span campaigns on different chains; resolve each campaign's chainId for the explorer link.
            var chainIds = await _uow.Campaigns.GetChainIdsByIdsAsync(items.Select(d => d.CampaignId), ct);

            return new PagedResultDto<DonationDto>
            {
                Items = items.Select(d => d.ToDto(chainIds.GetValueOrDefault(d.CampaignId))).ToList(),
                Page = request.Page < 1 ? 1 : request.Page,
                PageSize = request.PageSize is < 1 or > 100 ? 20 : request.PageSize,
                Total = total
            };
        }
    }
}
