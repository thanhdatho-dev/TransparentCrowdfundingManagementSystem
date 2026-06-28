namespace Infrastructure.Options
{
    /// <summary>
    /// Bound from the "Pinata" config section. Drives IPFS pinning of campaign media and
    /// spending-plan documents. <see cref="JwtToken"/> is a secret — belongs in user-secrets / env
    /// for production. When it's empty the app falls back to local disk storage.
    /// </summary>
    public class PinataOptions
    {
        /// <summary>Pinata scoped-key JWT, sent as a Bearer token to the pinning API.</summary>
        public string? JwtToken { get; set; }

        /// <summary>Pinning API base. Default is Pinata's public API.</summary>
        public string ApiUrl { get; set; } = "https://api.pinata.cloud";

        /// <summary>Gateway base used to build public URLs for pinned CIDs. Must end with "/ipfs/".</summary>
        public string GatewayBaseUrl { get; set; } = "https://gateway.pinata.cloud/ipfs/";

        /// <summary>True once a JWT is present — gates the IPFS-backed store vs. the local fallback.</summary>
        public bool IsConfigured => !string.IsNullOrWhiteSpace(JwtToken);
    }
}
