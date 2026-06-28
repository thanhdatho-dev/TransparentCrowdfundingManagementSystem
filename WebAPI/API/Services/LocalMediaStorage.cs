using Application.DTOs.Blockchain;
using Application.Interfaces.Services;

namespace API.Services
{
    /// <summary>
    /// Local-disk media store: writes uploads under <c>wwwroot/uploads</c> and returns a
    /// statically-served URL. Serves as the dev fallback for <see cref="IMediaStorage"/> (when no
    /// Pinata JWT is configured) AND as the <see cref="ITempMediaStorage"/> staging area for draft
    /// images regardless of the IPFS config — those are promoted to IPFS only at publish time.
    /// </summary>
    public class LocalMediaStorage : IMediaStorage, ITempMediaStorage
    {
        private const string UploadsFolder = "uploads";
        private const string UrlPrefix = "/" + UploadsFolder + "/";

        private readonly IWebHostEnvironment _env;
        private readonly ILogger<LocalMediaStorage> _logger;

        public LocalMediaStorage(IWebHostEnvironment env, ILogger<LocalMediaStorage> logger)
        {
            _env = env;
            _logger = logger;
        }

        public async Task<MediaUploadResultDto> SaveAsync(
            Stream content, string fileName, string contentType, CancellationToken ct = default)
        {
            var dir = UploadsDir();
            Directory.CreateDirectory(dir);

            // Never trust the client filename for the path; keep only its extension.
            var ext = Path.GetExtension(fileName);
            var storedName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(dir, storedName);

            await using (var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await content.CopyToAsync(fs, ct);

            var url = $"{UrlPrefix}{storedName}";
            _logger.LogInformation("Stored media '{File}' -> {Url}", fileName, url);
            return new MediaUploadResultDto { Url = url };
        }

        public bool IsTemp(string url) =>
            !string.IsNullOrEmpty(url) && url.StartsWith(UrlPrefix, StringComparison.Ordinal);

        public Task<Stream?> OpenReadAsync(string url, CancellationToken ct = default)
        {
            var path = ResolvePath(url);
            if (path is null || !File.Exists(path)) return Task.FromResult<Stream?>(null);
            Stream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            return Task.FromResult<Stream?>(stream);
        }

        public Task DeleteAsync(string url, CancellationToken ct = default)
        {
            var path = ResolvePath(url);
            if (path is not null && File.Exists(path))
            {
                try { File.Delete(path); }
                catch (IOException ex) { _logger.LogWarning(ex, "Failed to delete temp media {Url}", url); }
            }
            return Task.CompletedTask;
        }

        private string UploadsDir()
        {
            var webRoot = string.IsNullOrEmpty(_env.WebRootPath)
                ? Path.Combine(_env.ContentRootPath, "wwwroot")
                : _env.WebRootPath;
            return Path.Combine(webRoot, UploadsFolder);
        }

        /// <summary>Map a served <c>/uploads/{name}</c> url back to its on-disk path, guarding against
        /// path traversal (only a bare leaf name under the uploads folder is accepted).</summary>
        private string? ResolvePath(string url)
        {
            if (!IsTemp(url)) return null;
            var name = Path.GetFileName(url[UrlPrefix.Length..]);
            if (string.IsNullOrEmpty(name)) return null;
            return Path.Combine(UploadsDir(), name);
        }
    }
}
