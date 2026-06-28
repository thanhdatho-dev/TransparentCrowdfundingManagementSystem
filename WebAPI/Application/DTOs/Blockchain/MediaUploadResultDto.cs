namespace Application.DTOs.Blockchain
{
    /// <summary>Result of POST /media/upload — the stored asset's URL (and CID once IPFS-backed).</summary>
    public class MediaUploadResultDto
    {
        public string Url { get; set; } = null!;
        public string? Cid { get; set; }
    }
}
