using API.Authorization;
using API.Models.Requests.Admin;
using Application.Features.Admin.Commands.ApproveCampaign;
using Application.Features.Admin.Commands.BulkUpdateReportStatus;
using Application.Features.Admin.Commands.UpdateReportStatus;
using Application.Features.Admin.Commands.BanCampaign;
using Application.Features.Admin.Commands.OpenAppeal;
using Application.Features.Admin.Commands.RejectCampaign;
using Application.Features.Admin.Commands.ResolveAppeal;
using Application.Features.Admin.Commands.SuspendCampaign;
using Application.Features.Admin.Commands.UnsuspendCampaign;
using Application.Features.Admin.Queries.GetAppealById;
using Application.Features.Admin.Queries.GetAppeals;
using Application.Features.Admin.Queries.GetCampaignForReview;
using Application.Features.Admin.Queries.GetPendingCampaigns;
using Application.Features.Admin.Queries.GetReportById;
using Application.Features.Admin.Queries.GetReportedCampaigns;
using Application.Features.Admin.Queries.GetReports;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/admin")]
    [ApiController]
    [Authorize(Policy = AuthPolicies.Admin)]
    public class AdminController(ISender sender) : ApiControllerBase
    {
        private readonly ISender _sender = sender;

        // ---- Approval queue (3a, 3b) ----

        /// <summary>List campaigns in the review pipeline. Optional status filter
        /// (PENDING/VERIFIED/REJECTED, or ALL); defaults to PENDING (awaiting review). [admin, 3a]</summary>
        [HttpGet("campaigns/pending")]
        public async Task<IActionResult> GetPending(
            [FromQuery] string? status, [FromQuery] string? sort,
            [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var result = await _sender.Send(new GetPendingCampaignsQuery(page, pageSize, status, sort), ct);
            return Ok(result);
        }

        /// <summary>Full review detail of any campaign by id. [admin, 3a]</summary>
        [HttpGet("campaigns/{id:guid}")]
        public async Task<IActionResult> GetForReview(Guid id, CancellationToken ct)
        {
            var result = await _sender.Send(new GetCampaignForReviewQuery(id), ct);
            return Ok(result);
        }

        /// <summary>Approve → VERIFIED (creator may now publish on-chain). [admin, 3b]</summary>
        [HttpPost("campaigns/{id:guid}/approve")]
        public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
        {
            await _sender.Send(new ApproveCampaignCommand(id, ActorId ?? "admin"), ct);
            return Ok(new { message = "Đã phê duyệt chiến dịch." });
        }

        /// <summary>Reject → REJECTED + reason. [admin, 3b]</summary>
        [HttpPost("campaigns/{id:guid}/reject")]
        public async Task<IActionResult> Reject(Guid id, [FromBody] RejectCampaignRequest request, CancellationToken ct)
        {
            await _sender.Send(new RejectCampaignCommand(id, ActorId ?? "admin", request.Reason), ct);
            return Ok(new { message = "Đã từ chối chiến dịch." });
        }

        // ---- Complaints / reports (3c) ----

        /// <summary>Complaints rolled up per campaign — the triage list (one row per reported
        /// campaign, with counts). Optional status filter. [admin, 3c]</summary>
        [HttpGet("reports/by-campaign")]
        public async Task<IActionResult> GetReportedCampaigns(
            [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var result = await _sender.Send(new GetReportedCampaignsQuery(status, page, pageSize), ct);
            return Ok(result);
        }

        /// <summary>List complaints, optionally filtered by status and/or scoped to one campaign
        /// (campaignId — used by the reported-campaign detail view). [admin, 3c]</summary>
        [HttpGet("reports")]
        public async Task<IActionResult> GetReports(
            [FromQuery] string? status, [FromQuery] Guid? campaignId,
            [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var result = await _sender.Send(new GetReportsQuery(status, page, pageSize, campaignId), ct);
            return Ok(result);
        }

        /// <summary>Bulk-resolve every still-open complaint on a campaign in one action; each
        /// reporter is auto-notified (#6). [admin, 3c]</summary>
        [HttpPost("reports/campaign/{campaignId:guid}/bulk-status")]
        public async Task<IActionResult> BulkUpdateReportStatus(
            Guid campaignId, [FromBody] UpdateReportStatusRequest request, CancellationToken ct)
        {
            if (!Enum.TryParse<Domain.Enums.ReportStatus>(request.Status, ignoreCase: true, out var status)
                || status == Domain.Enums.ReportStatus.OPEN)
                return BadRequest(new { message = "Trạng thái không hợp lệ. Vui lòng dùng REVIEWING, RESOLVED hoặc REJECTED." });

            var count = await _sender.Send(new BulkUpdateReportStatusCommand(campaignId, status), ct);
            return Ok(new { message = $"Đã cập nhật {count} báo cáo sang trạng thái {status}.", count });
        }

        /// <summary>Complaint detail (reporter, reason, campaign). [admin, 3c]</summary>
        [HttpGet("reports/{id:guid}")]
        public async Task<IActionResult> GetReport(Guid id, CancellationToken ct)
        {
            var result = await _sender.Send(new GetReportByIdQuery(id), ct);
            return Ok(result);
        }

        /// <summary>Update a report's handling status → auto-notifies the reporter (#6). [admin, 3c]</summary>
        [HttpPost("reports/{id:guid}/status")]
        public async Task<IActionResult> UpdateReportStatus(Guid id, [FromBody] UpdateReportStatusRequest request, CancellationToken ct)
        {
            if (!Enum.TryParse<Domain.Enums.ReportStatus>(request.Status, ignoreCase: true, out var status))
                return BadRequest(new { message = "Trạng thái không hợp lệ. Vui lòng dùng REVIEWING, RESOLVED hoặc REJECTED." });

            await _sender.Send(new UpdateReportStatusCommand(id, status), ct);
            return Ok(new { message = "Đã cập nhật trạng thái báo cáo." });
        }

        // ---- Ban / appeal / suspend pipeline (3d) ----

        /// <summary>Start the 24h appeal timer → UNDER_APPEAL. [admin, 3d]</summary>
        [HttpPost("campaigns/{address}/open-appeal")]
        public async Task<IActionResult> OpenAppeal(string address, CancellationToken ct)
        {
            await _sender.Send(new OpenAppealCommand(address, ActorId ?? "admin"), ct);
            return Ok(new { message = "Đã mở cửa sổ kháng nghị (24 giờ)." });
        }

        /// <summary>Review appeals. Optional status filter (SUBMITTED/ACCEPTED/REJECTED). [admin, 3d]</summary>
        [HttpGet("appeals")]
        public async Task<IActionResult> GetAppeals(
            [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var result = await _sender.Send(new GetAppealsQuery(page, pageSize, status), ct);
            return Ok(result);
        }

        /// <summary>A single appeal's detail (content + evidence documents + campaign context). [admin, 3d]</summary>
        [HttpGet("appeals/{id:guid}")]
        public async Task<IActionResult> GetAppeal(Guid id, CancellationToken ct)
        {
            var result = await _sender.Send(new GetAppealByIdQuery(id), ct);
            return Ok(result);
        }

        /// <summary>Decide on a creator's appeal — accept (restore the campaign) or reject. The creator
        /// is auto-notified (#11). [admin, 3d]</summary>
        [HttpPost("appeals/{id:guid}/resolve")]
        public async Task<IActionResult> ResolveAppeal(Guid id, [FromBody] ResolveAppealRequest request, CancellationToken ct)
        {
            await _sender.Send(new ResolveAppealCommand(id, request.Accept, ActorId ?? "admin"), ct);
            return Ok(new { message = request.Accept ? "Đã chấp nhận kháng nghị; chiến dịch được khôi phục." : "Đã từ chối kháng nghị." });
        }

        /// <summary>Owner-sign the on-chain banCampaign — terminal takedown that refunds donors
        /// pro-rata and forfeits the creator deposit. [admin, 3d]</summary>
        [HttpPost("campaigns/{address}/ban")]
        public async Task<IActionResult> Ban(string address, CancellationToken ct)
        {
            var result = await _sender.Send(new BanCampaignCommand(address), ct);
            return Ok(result);
        }

        /// <summary>Suspend (reversible web2 hide; funds untouched). [admin, 3d]</summary>
        [HttpPost("campaigns/{address}/suspend")]
        public async Task<IActionResult> Suspend(string address, CancellationToken ct)
        {
            await _sender.Send(new SuspendCampaignCommand(address, ActorId ?? "admin"), ct);
            return Ok(new { message = "Đã tạm ẩn chiến dịch." });
        }

        /// <summary>Unsuspend (web2 restore back to NONE). [admin, 3d]</summary>
        [HttpPost("campaigns/{address}/unsuspend")]
        public async Task<IActionResult> Unsuspend(string address, CancellationToken ct)
        {
            await _sender.Send(new UnsuspendCampaignCommand(address, ActorId ?? "admin"), ct);
            return Ok(new { message = "Đã khôi phục chiến dịch." });
        }
    }
}
