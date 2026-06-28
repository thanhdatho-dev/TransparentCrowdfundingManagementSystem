using Application.DTOs.CampaignDTOs;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetCurrentProposal
{
    /// <summary>The campaign's latest proposal + live tally + quorum progress. [onchain-read, 1f]</summary>
    public record GetCurrentProposalQuery(string Address) : IRequest<ProposalDto?>;
}
