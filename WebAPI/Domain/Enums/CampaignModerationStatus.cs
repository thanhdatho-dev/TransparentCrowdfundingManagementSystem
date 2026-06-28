namespace Domain.Enums
{
    /// <summary>
    /// Moderation overlay, orthogonal to <see cref="CampaignWeb2Status"/>:
    /// NONE -> REPORTED -> UNDER_APPEAL -> (SUSPENDED | BANNED | back to NONE/restored).
    /// SUSPENDED = web2 hide (reversible, funds untouched). BANNED = the moderation episode ended in
    /// the on-chain banCampaign (donors refunded pro-rata, creator deposit forfeited) — terminal.
    /// NOTE: the int values keep SUSPENDED=3 / BANNED=4 (formerly the reverse) so existing DB rows
    /// stay semantically correct without a data migration after this 2026-06-23 rename.
    /// </summary>
    public enum CampaignModerationStatus
    {
        NONE = 0,
        REPORTED = 1,
        UNDER_APPEAL = 2,
        SUSPENDED = 3,
        BANNED = 4
    }
}
