namespace API.Models.Requests.Dev
{
    /// <summary>Inputs for the dev-only token minter. All optional — sensible defaults are applied.</summary>
    public class DevTokenRequest
    {
        /// <summary>Wallet to embed (lowercased). Defaults to a fixed test address.</summary>
        public string? Wallet { get; set; }

        /// <summary>NameIdentifier claim. Defaults to a random GUID (most endpoints key off the wallet, not this).</summary>
        public string? UserId { get; set; }

        /// <summary>Roles for the [admin]/[creator] policies, e.g. ["Admin"] or ["Creator"].</summary>
        public List<string>? Roles { get; set; }

        /// <summary>Sets the email_verified claim (needed for the [email] policy, e.g. submit-draft). Default true.</summary>
        public bool EmailVerified { get; set; } = true;

        /// <summary>Optional email claim.</summary>
        public string? Email { get; set; }

        /// <summary>Token lifetime in minutes. Default 720 (12h).</summary>
        public int? ExpiresMinutes { get; set; }
    }
}
