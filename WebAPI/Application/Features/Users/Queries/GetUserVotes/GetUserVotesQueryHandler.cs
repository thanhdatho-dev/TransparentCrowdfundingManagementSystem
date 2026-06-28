using Application.DTOs.CampaignDTOs;
using Application.DTOs.Common;
using Application.Mappers;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using Domain.ValueObjects;
using MediatR;

namespace Application.Features.Users.Queries.GetUserVotes
{
    public class GetUserVotesQueryHandler : IRequestHandler<GetUserVotesQuery, PagedResultDto<VoteDto>>
    {
        private readonly IUnitOfWork _uow;

        public GetUserVotesQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<PagedResultDto<VoteDto>> Handle(GetUserVotesQuery request, CancellationToken ct)
        {
            if (!WalletAddress.TryCreate(request.Address, out var wallet))
                throw new BusinessRuleViolationException("Địa chỉ ví không hợp lệ.", ErrorCodes.InvalidAddress);

            var (items, total) = await _uow.Proposals.ListVotesByVoterAsync(wallet!.Value, request.Page, request.PageSize, ct);

            // Votes span campaigns on different chains; resolve each campaign's chainId for the explorer link.
            var chainIds = await _uow.Campaigns.GetChainIdsByIdsAsync(items.Select(v => v.CampaignId), ct);

            return new PagedResultDto<VoteDto>
            {
                Items = items.Select(v => v.ToDto(chainIds.GetValueOrDefault(v.CampaignId))).ToList(),
                Page = request.Page < 1 ? 1 : request.Page,
                PageSize = request.PageSize is < 1 or > 100 ? 20 : request.PageSize,
                Total = total
            };
        }
    }
}
