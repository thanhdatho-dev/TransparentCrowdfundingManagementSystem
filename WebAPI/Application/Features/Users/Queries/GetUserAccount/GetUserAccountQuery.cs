using Application.DTOs.AuthDTOs;
using MediatR;

namespace Application.Features.Users.Queries.GetUserAccount
{
    /// <summary>Public account view: profile + activity summary for any address. [onchain-read+offchain, 1b,1c]</summary>
    public record GetUserAccountQuery(string Address) : IRequest<UserAccountDto>;
}
