namespace Domain.Enums
{
    /// <summary>
    /// Single unified lifecycle status for clients/UI. Collapses the two internal axes —
    /// the off-chain <see cref="CampaignWeb2Status"/> and the on-chain <see cref="CampaignState"/> —
    /// into one value the frontend can switch on without knowing the backend split.
    ///
    /// Web2-only phases (campaign exists only in web2, not yet on chain):
    ///   <list type="bullet">
    ///     <item>DRAFT       — being authored; editable.</item>
    ///     <item>PENDING     — submitted, awaiting admin review.</item>
    ///     <item>REJECTED    — admin rejected; editable + resubmittable.</item>
    ///     <item>PUBLISHABLE — admin approved (internally VERIFIED); creator may now publish on-chain.</item>
    ///   </list>
    /// On-chain phases (web2 status PUBLISHED → mirrors the effective chain state):
    ///   FUNDING, ACTIVE, BANNED, COMPLETED, FAIL, EXPIRED.
    /// </summary>
    public enum CampaignDisplayStatus
    {
        DRAFT,
        PENDING,
        REJECTED,
        PUBLISHABLE,
        FUNDING,
        ACTIVE,
        BANNED,
        COMPLETED,
        FAIL,
        EXPIRED
    }
}
