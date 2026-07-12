using Application.DTOs.CampaignDTOs;
using Application.Exceptions;
using Application.Mappers;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetCampaignProposals
{
    /// <summary>Full proposal history for a campaign, newest first (with effective state + quorum).</summary>
    public record GetCampaignProposalsQuery(string Address) : IRequest<IReadOnlyList<ProposalDto>>;

    public class GetCampaignProposalsQueryHandler
        : IRequestHandler<GetCampaignProposalsQuery, IReadOnlyList<ProposalDto>>
    {
        private readonly IUnitOfWork _uow;

        public GetCampaignProposalsQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<IReadOnlyList<ProposalDto>> Handle(GetCampaignProposalsQuery request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            var proposals = await _uow.Proposals.ListByCampaignAsync(campaign.Id, ct);
            var now = DateTime.UtcNow;
            return proposals.Select(p => p.ToDto(campaign.QuorumPercent, campaign.FundedAmount, now)).ToList();
        }
    }
}
