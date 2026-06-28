using Application.DTOs.CampaignDTOs;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetProposalVoters
{
    /// <summary>For/against breakdown + weights for a proposal. [onchain-read]</summary>
    public record GetProposalVotersQuery(string Address, long OnChainProposalId) : IRequest<ProposalVotersDto>;
}
