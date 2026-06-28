using API.Authorization;
using Application.Features.Notifications.Commands.MarkAllRead;
using Application.Features.Notifications.Commands.MarkRead;
using Application.Features.Notifications.Queries.GetNotifications;
using Application.Features.Notifications.Queries.GetUnreadCount;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    /// <summary>The signed-in user's in-app notification feed (keyed by their wallet).</summary>
    [Route("api/notifications")]
    [ApiController]
    [Authorize(Policy = AuthPolicies.Wallet)]
    public class NotificationsController(ISender sender) : ApiControllerBase
    {
        private readonly ISender _sender = sender;

        /// <summary>Paginated feed, newest first.</summary>
        [HttpGet]
        public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var wallet = WalletClaim;
            if (string.IsNullOrEmpty(wallet)) return Unauthorized();
            return Ok(await _sender.Send(new GetNotificationsQuery(wallet, page, pageSize), ct));
        }

        /// <summary>Unread badge count.</summary>
        [HttpGet("unread-count")]
        public async Task<IActionResult> UnreadCount(CancellationToken ct)
        {
            var wallet = WalletClaim;
            if (string.IsNullOrEmpty(wallet)) return Unauthorized();
            var count = await _sender.Send(new GetUnreadCountQuery(wallet), ct);
            return Ok(new { count });
        }

        /// <summary>Mark one notification read.</summary>
        [HttpPost("{id:guid}/read")]
        public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
        {
            var wallet = WalletClaim;
            if (string.IsNullOrEmpty(wallet)) return Unauthorized();
            await _sender.Send(new MarkNotificationReadCommand(id, wallet), ct);
            return Ok(new { message = "Đã đánh dấu đã đọc." });
        }

        /// <summary>Mark all of the caller's notifications read.</summary>
        [HttpPost("read-all")]
        public async Task<IActionResult> MarkAllRead(CancellationToken ct)
        {
            var wallet = WalletClaim;
            if (string.IsNullOrEmpty(wallet)) return Unauthorized();
            var updated = await _sender.Send(new MarkAllNotificationsReadCommand(wallet), ct);
            return Ok(new { updated });
        }
    }
}
