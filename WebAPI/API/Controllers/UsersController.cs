using API.Authorization;
using API.Models.Requests.Users;
using Application.Features.Users.Commands.UpdateProfile;
using Application.Features.Users.Queries.GetUserAccount;
using Application.Features.Users.Queries.GetUserCampaigns;
using Application.Features.Users.Queries.GetUserDonations;
using Application.Features.Users.Queries.GetUserVotes;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/users")]
    [ApiController]
    public class UsersController(ISender sender) : ApiControllerBase
    {
        private readonly ISender _sender = sender;

        /// <summary>Edit the caller's own profile (name, avatar, bio). [offchain, auth]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpPatch("me")]
        public async Task<IActionResult> UpdateMe([FromBody] UpdateProfileRequest request, CancellationToken ct)
        {
            var wallet = WalletClaim;
            if (string.IsNullOrEmpty(wallet)) return Unauthorized();

            var result = await _sender.Send(new UpdateProfileCommand(
                wallet, request.FirstName, request.LastName, request.AvatarUrl, request.Bio), ct);
            return Ok(result);
        }

        /// <summary>Profile + activity summary for any address. [onchain-read+offchain, 1b,1c]</summary>
        [HttpGet("{address}")]
        public async Task<IActionResult> GetAccount(string address, CancellationToken ct)
        {
            var result = await _sender.Send(new GetUserAccountQuery(address), ct);
            return Ok(result);
        }

        /// <summary>Donation history of the account. [onchain-read, 1b,1c]</summary>
        [HttpGet("{address}/donations")]
        public async Task<IActionResult> GetDonations(
            string address, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var result = await _sender.Send(new GetUserDonationsQuery(address, page, pageSize), ct);
            return Ok(result);
        }

        /// <summary>Campaigns created by the account. [onchain-read, 1c]</summary>
        [HttpGet("{address}/campaigns")]
        public async Task<IActionResult> GetCampaigns(
            string address, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var result = await _sender.Send(new GetUserCampaignsQuery(address, page, pageSize), ct);
            return Ok(result);
        }

        /// <summary>Voting history of the account. [onchain-read]</summary>
        [HttpGet("{address}/votes")]
        public async Task<IActionResult> GetVotes(
            string address, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var result = await _sender.Send(new GetUserVotesQuery(address, page, pageSize), ct);
            return Ok(result);
        }
    }
}
