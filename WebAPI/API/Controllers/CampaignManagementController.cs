using API.Authorization;
using API.Models.Requests.Campaigns;
using Application.Features.Campaigns.Commands.CreateDraft;
using Application.Features.Campaigns.Commands.DeleteDraft;
using Application.Features.Campaigns.Commands.LinkCampaign;
using Application.Features.Campaigns.Commands.PreparePublish;
using Application.Features.Campaigns.Commands.PublishCampaignUpdate;
using Application.Features.Campaigns.Commands.SubmitDraft;
using Application.Features.Campaigns.Commands.UpdateDraft;
using Application.Features.Campaigns.Queries.GetMyAppealCases;
using Application.Features.Campaigns.Queries.GetMyAppeals;
using Application.Features.Campaigns.Queries.GetMyCampaigns;
using Application.Features.Campaigns.Queries.GetPublishAllowance;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    /// <summary>
    /// Creator-facing draft lifecycle (keyed by draft id), separate from the public/address-keyed
    /// <see cref="CampaignsController"/>. Ownership is enforced per-command in the handlers using the
    /// authenticated wallet claim; we use the [wallet] policy rather than a [creator] role since
    /// any verified wallet may author its own campaigns.
    /// </summary>
    [Route("api/campaigns")]
    [ApiController]
    public class CampaignManagementController(ISender sender) : ApiControllerBase
    {
        private readonly ISender _sender = sender;

        /// <summary>Create a campaign draft. [offchain, auth, creator-owns, 2b]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpPost("draft")]
        public async Task<IActionResult> CreateDraft([FromBody] CreateDraftRequest request, CancellationToken ct)
        {
            var creator = WalletClaim;
            if (string.IsNullOrEmpty(creator)) return Unauthorized();

            var result = await _sender.Send(new CreateDraftCommand(
                creator, request.Title, request.Description, request.Category,
                request.FundingTarget, request.EndAt, request.ImageUrls, request.ChainId), ct);
            return Ok(result);
        }

        /// <summary>Edit a draft while DRAFT/REJECTED. [offchain, auth, creator-owns, 2b]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpPatch("draft/{id:guid}")]
        public async Task<IActionResult> UpdateDraft(Guid id, [FromBody] UpdateDraftRequest request, CancellationToken ct)
        {
            var creator = WalletClaim;
            if (string.IsNullOrEmpty(creator)) return Unauthorized();

            var result = await _sender.Send(new UpdateDraftCommand(
                id, creator, request.Title, request.Description, request.Category,
                request.FundingTarget, request.EndAt, request.ImageUrls, request.ChainId), ct);
            return Ok(result);
        }

        /// <summary>Submit a draft for admin review → PENDING. Requires wallet + email verified. [offchain, auth, wallet, email, creator-owns, 2b]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [Authorize(Policy = AuthPolicies.Email)]
        [HttpPost("draft/{id:guid}/submit")]
        public async Task<IActionResult> SubmitDraft(Guid id, CancellationToken ct)
        {
            var creator = WalletClaim;
            if (string.IsNullOrEmpty(creator)) return Unauthorized();

            await _sender.Send(new SubmitDraftCommand(id, creator), ct);
            return Ok(new { message = "Đã gửi chiến dịch để duyệt." });
        }

        /// <summary>Delete an own off-chain draft (DRAFT/PENDING/REJECTED/VERIFIED — never published).
        /// Used to discard a draft the creator no longer wants to submit. [offchain, auth, creator-owns, 2b]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpDelete("draft/{id:guid}")]
        public async Task<IActionResult> DeleteDraft(Guid id, CancellationToken ct)
        {
            var creator = WalletClaim;
            if (string.IsNullOrEmpty(creator)) return Unauthorized();

            await _sender.Send(new DeleteDraftCommand(id, creator), ct);
            return Ok(new { message = "Đã xóa bản nháp." });
        }

        /// <summary>Creator's campaigns across all statuses. [offchain+onchain-read, auth, 2a]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpGet("mine")]
        public async Task<IActionResult> GetMine([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var creator = WalletClaim;
            if (string.IsNullOrEmpty(creator)) return Unauthorized();

            var result = await _sender.Send(new GetMyCampaignsQuery(creator, page, pageSize), ct);
            return Ok(result);
        }

        /// <summary>Appeal requests against the creator's campaigns + deadlines. [offchain, auth, creator, 3d]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpGet("mine/appeals")]
        public async Task<IActionResult> GetMyAppeals(CancellationToken ct)
        {
            var creator = WalletClaim;
            if (string.IsNullOrEmpty(creator)) return Unauthorized();

            var result = await _sender.Send(new GetMyAppealsQuery(creator), ct);
            return Ok(result);
        }

        /// <summary>Campaigns the creator may appeal (UNDER_APPEAL) + their appeal history, for the
        /// creator's appeal page. [offchain, auth, creator, 3d]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpGet("mine/appeal-cases")]
        public async Task<IActionResult> GetMyAppealCases(CancellationToken ct)
        {
            var creator = WalletClaim;
            if (string.IsNullOrEmpty(creator)) return Unauthorized();

            var result = await _sender.Send(new GetMyAppealCasesQuery(creator), ct);
            return Ok(result);
        }

        /// <summary>Whether the platform is approved for the 5% publish fee. [onchain-read, auth, 2b]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpGet("draft/{id:guid}/publish-allowance")]
        public async Task<IActionResult> GetPublishAllowance(Guid id, [FromQuery] int chainId, CancellationToken ct)
        {
            var creator = WalletClaim;
            if (string.IsNullOrEmpty(creator)) return Unauthorized();

            var result = await _sender.Send(new GetPublishAllowanceQuery(id, creator, ChainOrDefault(chainId)), ct);
            return Ok(result);
        }

        /// <summary>Build approve(platform 5% fee)+publishCampaign once status=VERIFIED. [tx-prepare, auth, creator-owns, 2b]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpPost("draft/{id:guid}/prepare-publish")]
        public async Task<IActionResult> PreparePublish(Guid id, [FromQuery] int chainId, CancellationToken ct)
        {
            var creator = WalletClaim;
            if (string.IsNullOrEmpty(creator)) return Unauthorized();

            var result = await _sender.Send(new PreparePublishCommand(id, creator, ChainOrDefault(chainId)), ct);
            return Ok(result);
        }

        // The campaign isn't linked at publish time, so the target chain comes from the client. Fall back
        // to the primary chain (Sepolia) when the client omits it (older clients / single-chain callers).
        private const int DefaultChainId = 11155111;
        private static int ChainOrDefault(int chainId) => chainId == 0 ? DefaultChainId : chainId;

        /// <summary>Bind the new clone address to its verified draft → PUBLISHED. [offchain, auth, creator-owns, 2b]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpPost("link")]
        public async Task<IActionResult> Link([FromBody] LinkCampaignRequest request, CancellationToken ct)
        {
            var creator = WalletClaim;
            if (string.IsNullOrEmpty(creator)) return Unauthorized();

            await _sender.Send(new LinkCampaignCommand(request.DraftId, request.ChainId, request.CloneAddress, creator), ct);
            return Ok(new { message = "Đã liên kết và phát hành chiến dịch." });
        }

        /// <summary>Publish an activity/blog update on the creator's campaign → notifies donors (#4). [offchain, auth, creator-owns]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpPost("{address}/updates")]
        public async Task<IActionResult> PublishUpdate(string address, [FromBody] PublishUpdateRequest request, CancellationToken ct)
        {
            var creator = WalletClaim;
            if (string.IsNullOrEmpty(creator)) return Unauthorized();

            var result = await _sender.Send(
                new PublishCampaignUpdateCommand(address, creator, request.Title, request.Body), ct);
            return Ok(result);
        }
    }
}
