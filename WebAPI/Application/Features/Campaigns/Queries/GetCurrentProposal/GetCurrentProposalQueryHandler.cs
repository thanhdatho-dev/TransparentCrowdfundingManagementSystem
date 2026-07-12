using Application.DTOs.CampaignDTOs;
using Application.Mappers;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetCurrentProposal
{
    public class GetCurrentProposalQueryHandler : IRequestHandler<GetCurrentProposalQuery, ProposalDto?>
    {
        private readonly IUnitOfWork _uow;

        public GetCurrentProposalQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<ProposalDto?> Handle(GetCurrentProposalQuery request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            var proposal = await _uow.Proposals.GetCurrentByCampaignAsync(campaign.Id, ct);
            return proposal?.ToDto(campaign.QuorumPercent, campaign.FundedAmount, DateTime.UtcNow);
        }
    }
}
