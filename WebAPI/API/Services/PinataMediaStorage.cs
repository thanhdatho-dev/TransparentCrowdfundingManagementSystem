using System.Net.Http.Headers;
using System.Text.Json;
using Application.DTOs.Blockchain;
using Application.Interfaces.Services;
using Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace API.Services
{
    /// <summary>
    /// IPFS-backed media store: pins uploads to IPFS through Pinata and returns the content CID plus
    /// a public gateway URL. This is the transparency path the platform is built around — campaign
    /// images and spending-plan documents become content-addressed and independently verifiable,
    /// and proposal CIDs are what gets written on-chain. Implements the same <see cref="IMediaStorage"/>
    /// contract as the dev disk store, so controllers/handlers don't change.
    /// </summary>
    public class PinataMediaStorage : IMediaStorage
    {
        private readonly HttpClient _http;
        private readonly PinataOptions _opt;
        private readonly ILogger<PinataMediaStorage> _logger;

        public PinataMediaStorage(HttpClient http, IOptions<PinataOptions> opt, ILogger<PinataMediaStorage> logger)
        {
            _http = http;
            _opt = opt.Value;
            _logger = logger;
        }

        public async Task<MediaUploadResultDto> SaveAsync(
            Stream content, string fileName, string contentType, CancellationToken ct = default)
        {
            // Never trust the client path; keep only a safe leaf name for the pin's label.
            var safeName = Path.GetFileName(fileName);
            if (string.IsNullOrWhiteSpace(safeName)) safeName = "upload";

            using var form = new MultipartFormDataContent();

            var fileContent = new StreamContent(content);
            if (!string.IsNullOrWhiteSpace(contentType))
                fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            form.Add(fileContent, "file", safeName);

            // pinataMetadata.name shows up in the Pinata dashboard; JsonSerializer escapes the name.
            form.Add(new StringContent($"{{\"name\":{JsonSerializer.Serialize(safeName)}}}"), "pinataMetadata");

            using var resp = await _http
                .PostAsync("/pinning/pinFileToIPFS", form, ct)
                .ConfigureAwait(false);

            var body = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                _logger.LogError("Pinata pin failed ({Status}): {Body}", (int)resp.StatusCode, body);
                throw new InvalidOperationException($"IPFS pinning failed ({(int)resp.StatusCode}).");
            }

            using var doc = JsonDocument.Parse(body);
            var cid = doc.RootElement.TryGetProperty("IpfsHash", out var hashEl)
                ? hashEl.GetString()
                : null;
            if (string.IsNullOrWhiteSpace(cid))
                throw new InvalidOperationException("Pinata response did not include an IPFS hash.");

            var url = $"{_opt.GatewayBaseUrl}{cid}";
            _logger.LogInformation("Pinned media '{File}' -> ipfs://{Cid}", safeName, cid);
            return new MediaUploadResultDto { Url = url, Cid = cid };
        }
    }
}
