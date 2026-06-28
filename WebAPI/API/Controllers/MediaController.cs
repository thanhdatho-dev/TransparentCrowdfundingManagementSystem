using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/media")]
    [ApiController]
    public class MediaController(IMediaStorage storage) : ControllerBase
    {
        private const long MaxBytes = 10 * 1024 * 1024; // 10 MB
        private static readonly string[] AllowedContentTypes =
            ["image/jpeg", "image/png", "image/webp", "image/gif", "application/pdf"];
        private static readonly string[] AllowedImageTypes =
            ["image/jpeg", "image/png", "image/webp", "image/gif"];

        private readonly IMediaStorage _storage = storage;

        /// <summary>Upload an image/doc → permanent URL/CID (IPFS when configured). Used for proposal
        /// and appeal documents whose CID is referenced on-chain. [offchain, auth, 2b]</summary>
        [Authorize]
        [HttpPost("upload")]
        [RequestSizeLimit(MaxBytes)]
        public async Task<IActionResult> Upload(IFormFile file, CancellationToken ct)
        {
            if (Validate(file, AllowedContentTypes) is { } bad) return bad;

            await using var stream = file.OpenReadStream();
            var result = await _storage.SaveAsync(stream, file.FileName, file.ContentType, ct);
            return Ok(result);
        }

        /// <summary>Stage a campaign DRAFT image to temporary local storage (NOT IPFS). The image is
        /// promoted to permanent IPFS storage only when the campaign is published, so drafts that are
        /// never published don't consume permanent pins. [offchain, auth, 2b]</summary>
        [Authorize]
        [HttpPost("upload-temp")]
        [RequestSizeLimit(MaxBytes)]
        public async Task<IActionResult> UploadTemp(
            IFormFile file, [FromServices] ITempMediaStorage temp, CancellationToken ct)
        {
            if (Validate(file, AllowedImageTypes) is { } bad) return bad;

            await using var stream = file.OpenReadStream();
            var result = await temp.SaveAsync(stream, file.FileName, file.ContentType, ct);
            return Ok(result);
        }

        private IActionResult? Validate(IFormFile file, string[] allowed)
        {
            if (file is null || file.Length == 0)
                return BadRequest(new { error = "Chưa chọn tệp để tải lên." });
            if (file.Length > MaxBytes)
                return BadRequest(new { error = "Tệp vượt quá giới hạn 10 MB." });
            if (!allowed.Contains(file.ContentType))
                return BadRequest(new { error = $"Định dạng tệp '{file.ContentType}' không được hỗ trợ." });
            return null;
        }
    }
}
