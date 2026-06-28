namespace API.Authorization
{
    /// <summary>Policy names matching the API spec guards: [wallet] [email] [creator] [donor] [admin].</summary>
    public static class AuthPolicies
    {
        public const string Wallet = "wallet";   // wallet-verified (SIWE)
        public const string Email = "email";     // email-verified
        public const string Creator = "creator"; // Creator role (per-campaign ownership checked in handlers)
        public const string Donor = "donor";     // on-chain donor of the route's campaign
        public const string Admin = "admin";     // Admin role
    }
}
