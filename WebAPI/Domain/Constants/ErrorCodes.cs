namespace Domain.Constants
{
    public static class ErrorCodes
    {
        // Auth
        public const string InvalidWallet = "INVALID_WALLET";
        public const string EmailAlreadyUsed = "EMAIL_ALREADY_USED";
        public const string EmailNotConfirmed = "EMAIL_NOT_CONFIRMED";
        public const string InvalidOTP = "INVALID_OTP";
        public const string OTPMismatch = "OTP_MISMATCH";
        public const string Unauthorized = "UNAUTHORIZED";
        public const string Forbidden = "FORBIDDEN";

        // Entity
        public const string NotFound = "NOT_FOUND";
        public const string AlreadyExists = "ALREADY_EXISTS";

        // Validation
        public const string ValidationError = "VALIDATION_ERROR";

        // Campaign
        public const string CampaignNotFound = "CAMPAIGN_NOT_FOUND";
        public const string InvalidFundingTarget = "INVALID_FUNDING_TARGET";
        public const string InvalidCampaignStatus = "INVALID_CAMPAIGN_STATUS";
        public const string CampaignNotPublished = "CAMPAIGN_NOT_PUBLISHED";

        // On-chain prepare / donations
        public const string NotInFundingState = "NOT_IN_FUNDING_STATE";
        public const string CreatorCannotDonate = "CREATOR_CANNOT_DONATE";
        public const string DonationBelowMinimum = "DONATION_BELOW_MINIMUM";
        public const string InsufficientBalance = "INSUFFICIENT_BALANCE";
        public const string InvalidAmount = "INVALID_AMOUNT";
        public const string InvalidAddress = "INVALID_ADDRESS";

        // Infrastructure / cross-cutting (mapped by the global exception handler)
        public const string BlockchainUnavailable = "BLOCKCHAIN_UNAVAILABLE";
        public const string TransactionReverted = "TRANSACTION_REVERTED";
        public const string Conflict = "CONFLICT";
        public const string BadRequest = "BAD_REQUEST";
        public const string RequestCancelled = "REQUEST_CANCELLED";
        public const string InternalError = "INTERNAL_ERROR";
    }
}
