namespace Domain.Enums
{
    /// <summary>
    /// On-chain proposal lifecycle. Values MUST match the Solidity enum ordinals.
    /// </summary>
    public enum ProposalState
    {
        VOTING = 0,
        APPROVED = 1,
        FAIL = 2,
        EXECUTED = 3
    }
}
