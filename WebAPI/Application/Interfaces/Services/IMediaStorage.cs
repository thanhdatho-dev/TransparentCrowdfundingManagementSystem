using Application.DTOs.Blockchain;

namespace Application.Interfaces.Services
{
    /// <summary>
    /// Stores campaign media (images/docs) and returns a public URL/CID. The dev implementation
    /// writes to local disk; production swaps in a CDN/IPFS-backed store behind the same contract.
    /// </summary>
    public interface IMediaStorage
    {
        Task<MediaUploadResultDto> SaveAsync(Stream content, string fileName, string contentType, CancellationToken ct = default);
    }
}
