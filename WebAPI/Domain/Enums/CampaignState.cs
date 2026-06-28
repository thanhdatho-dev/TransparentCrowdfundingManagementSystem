namespace Domain.Enums
{
    /// <summary>
    /// On-chain campaign lifecycle, mirrored from the Campaign clone contract.
    /// Values MUST match the Solidity enum ordinals exactly (used by the indexer).
    /// Transitions on-chain are LAZY (resolved only on a state-touching tx / syncState);
    /// the indexer computes the effective state off-chain.
    /// </summary>
    public enum CampaignState
    {
        FUNDING = 0,
        FAIL = 1,
        ACTIVE = 2,
        BANNED = 3,
        COMPLETED = 4,
        EXPIRED = 5
    }
}
