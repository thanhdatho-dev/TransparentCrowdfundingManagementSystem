using Application.DTOs.CampaignDTOs;
using Application.DTOs.Common;
using MediatR;

namespace Application.Features.Users.Queries.GetUserVotes
{
    /// <summary>Voting history of an account. [onchain-read]</summary>
    public record GetUserVotesQuery(string Address, int Page, int PageSize)
        : IRequest<PagedResultDto<VoteDto>>;
}
