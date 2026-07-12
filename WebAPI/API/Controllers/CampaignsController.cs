using API.Authorization;
using API.Models.Requests.Campaigns;
using Application.Features.Campaigns.Commands.FileReport;
using Application.Features.Campaigns.Commands.PrepareCreateProposal;
using Application.Features.Campaigns.Commands.PrepareCreatorFee;
using Application.Features.Campaigns.Commands.PrepareDonate;
using Application.Features.Campaigns.Commands.PrepareExecuteProposal;
using Application.Features.Campaigns.Commands.PrepareSyncState;
using Application.Features.Campaigns.Commands.PrepareVote;
using Application.Features.Campaigns.Commands.PrepareWithdraw;
using Application.Features.Campaigns.Commands.SubmitAppeal;
using Application.Features.Campaigns.Queries.GetCampaignAllowance;
using Application.Features.Campaigns.Queries.GetCampaignByAddress;
using Application.Features.Campaigns.Queries.GetCampaignById;
using Application.Features.Campaigns.Queries.GetCampaignDonations;
using Application.Features.Campaigns.Queries.GetCampaignProposals;
using Application.Features.Campaigns.Queries.GetCampaigns;
using Application.Features.Campaigns.Queries.GetCampaignUpdates;
using Application.Features.Campaigns.Queries.GetCurrentProposal;
using Application.Features.Campaigns.Queries.GetDonationById;
using Application.Features.Campaigns.Queries.GetMyReports;
using Application.Features.Campaigns.Queries.GetProposalVoters;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/campaigns")]
    [ApiController]
    public class CampaignsController(ISender sender) : ApiControllerBase
    {
        private readonly ISender _sender = sender;

        // ---- Discovery & detail (public) ----

        /// <summary>Browse published campaigns, filtered by on-chain state and category. [1a]</summary>
        [HttpGet]
        public async Task<IActionResult> GetCampaigns(
            [FromQuery] string? status,
            [FromQuery] string? category,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken ct = default)
        {
            var result = await _sender.Send(new GetCampaignsQuery(status, category, page, pageSize), ct);
            return Ok(result);
        }

        /// <summary>Campaign detail: cached on-chain state + metadata. [1a/1b]</summary>
        [HttpGet("{address}")]
        public async Task<IActionResult> GetCampaign(string address, CancellationToken ct)
        {
            var result = await _sender.Send(new GetCampaignByAddressQuery(address), ct);
            return Ok(result);
        }

        /// <summary>
        /// Campaign detail by id, in ANY state (draft/pending/verified/published) — use this before a
        /// campaign has an on-chain address. Published campaigns are public; unpublished ones are
        /// visible only to their creator or an admin (else 404). Anonymous-allowed; the wallet claim
        /// is read when a token is present. [offchain+onchain-read, 1a/2a]
        /// </summary>
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetCampaignById(Guid id, CancellationToken ct)
        {
            var result = await _sender.Send(
                new GetCampaignByIdQuery(id, WalletClaim, User.IsInRole("Admin")), ct);
            return Ok(result);
        }

        /// <summary>Donation activity for the campaign. [onchain-read, 1b]</summary>
        [HttpGet("{address}/donations")]
        public async Task<IActionResult> GetDonations(
            string address, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var result = await _sender.Send(new GetCampaignDonationsQuery(address, page, pageSize), ct);
            return Ok(result);
        }

        /// <summary>One donation's detail (links to the donor account). [onchain-read, 1b]</summary>
        [HttpGet("{address}/donations/{id:guid}")]
        public async Task<IActionResult> GetDonation(string address, Guid id, CancellationToken ct)
        {
            var result = await _sender.Send(new GetDonationByIdQuery(address, id), ct);
            return Ok(result);
        }

        /// <summary>Campaign activity/blog updates, newest first. [offchain]</summary>
        [HttpGet("{address}/updates")]
        public async Task<IActionResult> GetUpdates(
            string address, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var result = await _sender.Send(new GetCampaignUpdatesQuery(address, page, pageSize), ct);
            return Ok(result);
        }

        /// <summary>Whether the donor needs an approve step before donating. [onchain-read, 1d]</summary>
        [HttpGet("{address}/allowance/{donor}")]
        public async Task<IActionResult> GetAllowance(
            string address, string donor, [FromQuery] string? amount, CancellationToken ct)
        {
            var result = await _sender.Send(new GetCampaignAllowanceQuery(address, donor, amount), ct);
            return Ok(result);
        }

        // ---- Donate ----

        /// <summary>Pre-validate then build the approve(if needed)+donate unsigned tx payloads. [tx-prepare, auth, wallet, 1d]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpPost("{address}/prepare-donate")]
        public async Task<IActionResult> PrepareDonate(string address, [FromBody] PrepareDonateRequest request, CancellationToken ct)
        {
            var donor = WalletClaim;
            if (string.IsNullOrEmpty(donor)) return Unauthorized();

            var result = await _sender.Send(new PrepareDonateCommand(address, donor, request.Amount), ct);
            return Ok(result);
        }

        /// <summary>Build the unsigned withdraw (donor reclaim on FAIL/EXPIRED/SUSPENDED). [tx-prepare, auth, wallet]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpPost("{address}/prepare-withdraw")]
        public async Task<IActionResult> PrepareWithdraw(string address, CancellationToken ct)
        {
            var donor = WalletClaim;
            if (string.IsNullOrEmpty(donor)) return Unauthorized();

            var result = await _sender.Send(new PrepareWithdrawCommand(address, donor), ct);
            return Ok(result);
        }

        // ---- Report (must be an on-chain donor) ----

        /// <summary>File a report; the [donor] policy verifies the caller is an on-chain donor. [offchain, auth, donor, 1e]</summary>
        [Authorize(Policy = AuthPolicies.Donor)]
        [HttpPost("{address}/reports")]
        public async Task<IActionResult> FileReport(string address, [FromBody] FileReportRequest request, CancellationToken ct)
        {
            var reporter = WalletClaim;
            if (string.IsNullOrEmpty(reporter)) return Unauthorized();

            var result = await _sender.Send(new FileReportCommand(address, reporter, request.Reason, request.Documents), ct);
            return Ok(result);
        }

        /// <summary>The caller's own reports on this campaign. [offchain, auth, 1e]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpGet("{address}/reports/mine")]
        public async Task<IActionResult> GetMyReports(string address, CancellationToken ct)
        {
            var reporter = WalletClaim;
            if (string.IsNullOrEmpty(reporter)) return Unauthorized();

            var result = await _sender.Send(new GetMyReportsQuery(address, reporter), ct);
            return Ok(result);
        }

        // ---- Proposals / voting ----

        /// <summary>Full proposal history, newest first (with effective state). [onchain-read]</summary>
        [HttpGet("{address}/proposals")]
        public async Task<IActionResult> GetProposals(string address, CancellationToken ct)
        {
            var result = await _sender.Send(new GetCampaignProposalsQuery(address), ct);
            return Ok(result);
        }

        /// <summary>Active proposal + live tally + quorum progress. [onchain-read, 1f]</summary>
        [HttpGet("{address}/proposals/current")]
        public async Task<IActionResult> GetCurrentProposal(string address, CancellationToken ct)
        {
            var result = await _sender.Send(new GetCurrentProposalQuery(address), ct);
            return Ok(result);
        }

        /// <summary>For/against breakdown + weights. [onchain-read]</summary>
        [HttpGet("{address}/proposals/{id:long}/voters")]
        public async Task<IActionResult> GetProposalVoters(string address, long id, CancellationToken ct)
        {
            var result = await _sender.Send(new GetProposalVotersQuery(address, id), ct);
            return Ok(result);
        }

        /// <summary>Build castVote(isFor); checks the caller is a donor + hasn't voted. [tx-prepare, auth, wallet, donor, 1f]</summary>
        [Authorize(Policy = AuthPolicies.Donor)]
        [HttpPost("{address}/proposals/{id:long}/prepare-vote")]
        public async Task<IActionResult> PrepareVote(string address, long id, [FromBody] PrepareVoteRequest request, CancellationToken ct)
        {
            var voter = WalletClaim;
            if (string.IsNullOrEmpty(voter)) return Unauthorized();

            var result = await _sender.Send(new PrepareVoteCommand(address, id, voter, request.IsFor), ct);
            return Ok(result);
        }

        /// <summary>Build createProposal(ipfsCID, amount, endAt). [tx-prepare, auth, creator-owns, 2c]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpPost("{address}/proposals/prepare")]
        public async Task<IActionResult> PrepareCreateProposal(string address, [FromBody] PrepareCreateProposalRequest request, CancellationToken ct)
        {
            var creator = WalletClaim;
            if (string.IsNullOrEmpty(creator)) return Unauthorized();

            var result = await _sender.Send(
                new PrepareCreateProposalCommand(address, creator, request.IpfsCids, request.Amount, request.EndAt), ct);
            return Ok(result);
        }

        /// <summary>Build executeProposal once the proposal is APPROVED. [tx-prepare, auth, creator-owns, 2d]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpPost("{address}/proposals/prepare-execute")]
        public async Task<IActionResult> PrepareExecuteProposal(string address, CancellationToken ct)
        {
            var creator = WalletClaim;
            if (string.IsNullOrEmpty(creator)) return Unauthorized();

            var result = await _sender.Send(new PrepareExecuteProposalCommand(address, creator), ct);
            return Ok(result);
        }

        /// <summary>Build syncState to resolve a stale proposal/campaign. [tx-prepare, auth, 2e]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpPost("{address}/prepare-sync")]
        public async Task<IActionResult> PrepareSync(string address, CancellationToken ct)
        {
            var result = await _sender.Send(new PrepareSyncStateCommand(address), ct);
            return Ok(result);
        }

        /// <summary>Build withdrawCreatorFee on FAIL/COMPLETED. [tx-prepare, auth, creator-owns, 2e]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpPost("{address}/prepare-creator-fee")]
        public async Task<IActionResult> PrepareCreatorFee(string address, CancellationToken ct)
        {
            var creator = WalletClaim;
            if (string.IsNullOrEmpty(creator)) return Unauthorized();

            var result = await _sender.Send(new PrepareCreatorFeeCommand(address, creator), ct);
            return Ok(result);
        }

        // ---- Appeal ----

        /// <summary>Submit an appeal for a reported campaign (stops the 24h auto-suspend). [offchain, auth, creator-owns, 3d]</summary>
        [Authorize(Policy = AuthPolicies.Wallet)]
        [HttpPost("{address}/appeals")]
        public async Task<IActionResult> SubmitAppeal(string address, [FromBody] SubmitAppealRequest request, CancellationToken ct)
        {
            var creator = WalletClaim;
            if (string.IsNullOrEmpty(creator)) return Unauthorized();

            var result = await _sender.Send(new SubmitAppealCommand(address, creator, request.Content, request.Documents), ct);
            return Ok(result);
        }
    }
}
