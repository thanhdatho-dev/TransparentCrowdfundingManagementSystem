using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Constants
{
    public static class AuthConstants
    {
        public const int OTPLength = 6;
        public const int OTPExpiryMinutes = 5;
        public const int RefreshTokenExpiryDays = 7;

        // Role names (match the seeded IdentityRoles and the authorization policies).
        public const string AdminRole = "Admin";

        // JWT custom claim types.
        public const string WalletClaim = "wallet";
        public const string WalletVerifiedClaim = "wallet_verified";
        public const string EmailVerifiedClaim = "email_verified";

        // SIWE nonce.
        public const int SiweNonceExpiryMinutes = 10;
        public const string SiweNonceKeyPrefix = "siwe-nonce:";
    }
}
