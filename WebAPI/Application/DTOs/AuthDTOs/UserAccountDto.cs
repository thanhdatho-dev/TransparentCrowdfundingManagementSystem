namespace Application.DTOs.AuthDTOs
{
    /// <summary>
    /// Public account view: web2 profile fields + an on-chain activity summary
    /// (campaigns donated to, campaigns created, total donated). Built for any address,
    /// even one with on-chain activity but no registered account (profile fields null).
    /// </summary>
    public class UserAccountDto
    {
        public string WalletAddress { get; set; } = null!;
        public bool IsRegistered { get; set; }
        public string? Email { get; set; }
        public bool EmailConfirmed { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? AvatarUrl { get; set; }
        public string? Bio { get; set; }

        public int CampaignsDonatedCount { get; set; }
        public int CampaignsCreatedCount { get; set; }
        public string TotalDonated { get; set; } = "0";
    }
}
