using System.Numerics;
using Application.DTOs.CampaignDTOs;
using Application.Mappers;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetProposalVoters
{
    public class GetProposalVotersQueryHandler : IRequestHandler<GetProposalVotersQuery, ProposalVotersDto>
    {
        private readonly IUnitOfWork _uow;

        public GetProposalVotersQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<ProposalVotersDto> Handle(GetProposalVotersQuery request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            var proposal = await _uow.Proposals.GetByCampaignAndOnChainIdAsync(campaign.Id, request.OnChainProposalId, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy đề xuất.", ErrorCodes.NotFound);

            var votes = await _uow.Proposals.ListVotesByProposalAsync(proposal.Id, ct);

            var forWeight = votes.Where(v => v.IsFor).Aggregate(BigInteger.Zero, (a, v) => a + v.Weight);
            var againstWeight = votes.Where(v => !v.IsFor).Aggregate(BigInteger.Zero, (a, v) => a + v.Weight);

            return new ProposalVotersDto
            {
                OnChainProposalId = proposal.OnChainProposalId,
                ForWeight = forWeight.ToString(),
                AgainstWeight = againstWeight.ToString(),
                ForCount = votes.Count(v => v.IsFor),
                AgainstCount = votes.Count(v => !v.IsFor),
                Votes = votes.Select(v => v.ToDto()).ToList()
            };
        }
    }
}
