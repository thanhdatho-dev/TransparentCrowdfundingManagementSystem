namespace Domain.Enums
{
    /// <summary>
    /// Off-chain (web2) moderation/publication lifecycle:
    /// DRAFT -> PENDING -> (REJECTED | VERIFIED) -> PUBLISHED (mirrors chain after publish).
    /// Only PUBLISHED (and not banned) campaigns are listed publicly.
    /// </summary>
    public enum CampaignWeb2Status
    {
        DRAFT = 0,
        PENDING = 1,
        REJECTED = 2,
        VERIFIED = 3,
        PUBLISHED = 4
    }
}
