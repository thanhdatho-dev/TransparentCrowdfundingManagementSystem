using API.Models.Requests.Transactions;
using Application.Features.Transactions.Commands.TrackTransaction;
using Application.Features.Transactions.Queries.GetTransactionStatus;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/transactions")]
    [ApiController]
    public class TransactionsController(ISender sender) : ApiControllerBase
    {
        private readonly ISender _sender = sender;

        /// <summary>Register a submitted tx hash for status tracking. [offchain, auth, 1d]</summary>
        [Authorize]
        [HttpPost("track")]
        public async Task<IActionResult> Track([FromBody] TrackTransactionRequest request, CancellationToken ct)
        {
            // Prefer the verified wallet as the sender; fall back to the user id for non-wallet flows.
            var from = WalletClaim ?? ActorId;
            if (string.IsNullOrEmpty(from)) return Unauthorized();

            await _sender.Send(new TrackTransactionCommand(request.TxHash, request.Type, from, request.CampaignAddress), ct);
            return Ok(new { message = "Đang theo dõi giao dịch." });
        }

        /// <summary>Tx status (pending/confirmed/failed). [onchain-read, 1d]</summary>
        [HttpGet("{hash}")]
        public async Task<IActionResult> GetStatus(string hash, CancellationToken ct)
        {
            var result = await _sender.Send(new GetTransactionStatusQuery(hash), ct);
            return Ok(result);
        }
    }
}
