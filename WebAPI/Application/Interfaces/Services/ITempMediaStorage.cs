using Application.DTOs.Blockchain;

namespace Application.Interfaces.Services
{
    /// <summary>
    /// Temporary, local-disk staging store for campaign DRAFT images. Draft images are NOT pinned to
    /// IPFS while a campaign is being authored/reviewed (that would waste permanent pins on drafts that
    /// may never publish); they live here behind a served <c>/uploads</c> URL so the creator and the
    /// admin reviewer can still see them. On publish, <see cref="IMediaStorage"/> promotes each staged
    /// image to permanent IPFS storage and the temp file is removed. Distinct from
    /// <see cref="IMediaStorage"/>, which is the permanent (IPFS) path used for proposal/appeal docs.
    /// </summary>
    public interface ITempMediaStorage
    {
        /// <summary>Stage an upload to local disk and return its served <c>/uploads/...</c> URL.</summary>
        Task<MediaUploadResultDto> SaveAsync(Stream content, string fileName, string contentType, CancellationToken ct = default);

        /// <summary>True when <paramref name="url"/> points at a staged temp file (not already permanent/IPFS).</summary>
        bool IsTemp(string url);

        /// <summary>Open a staged file for reading (e.g. to re-upload it to IPFS), or null if missing.</summary>
        Task<Stream?> OpenReadAsync(string url, CancellationToken ct = default);

        /// <summary>Remove a staged file. No-op if it isn't a temp url or no longer exists.</summary>
        Task DeleteAsync(string url, CancellationToken ct = default);
    }
}
