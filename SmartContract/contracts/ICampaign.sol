// SPDX-License-Identifier: MIT
pragma solidity ^0.8.20;

/// @title ICampaign
/// @notice Interface for a single crowdfunding Campaign (EIP-1167 clone target).
/// @dev Declares the shared types, events, errors and external API surface used
///      by the implementation and the platform factory.
interface ICampaign {
    /* -------------------------------------------------------------------------- */
    /*                                    Enums                                    */
    /* -------------------------------------------------------------------------- */

    /// @notice Lifecycle states of a campaign.
    enum CampaignState {
        FUNDING,
        FAIL,
        ACTIVE,
        BANNED,
        COMPLETED,
        EXPIRED
    }

    /// @notice Lifecycle states of a single spending proposal.
    enum ProposalState {
        VOTING,
        APPROVED,
        FAIL,
        EXECUTED
    }

    /* -------------------------------------------------------------------------- */
    /*                                   Structs                                   */
    /* -------------------------------------------------------------------------- */

    /// @notice A single donation entry (duplicate donor addresses allowed).
    struct DonatingRecord {
        address donor;
        uint256 amount;
        uint256 donatedAt;
    }

    /// @notice A creator spending proposal voted on by donors.
    struct Proposal {
        uint256 id;
        uint256 amount;
        uint256 forVotes;
        uint256 againstVotes;
        uint256 startAt;
        uint256 endAt;
        bytes[] ipfsCID;
        ProposalState state;
    }

    /// @notice Aggregated, read-only snapshot of a campaign's full state.
    /// @dev Returned by {getCampaignInfo} for backend/frontend consumption.
    struct CampaignInfo {
        address factory;
        address creator;
        CampaignState state;
        uint256 creatorFee;
        uint256 fundingTarget;
        uint256 fundedAmount;
        uint256 spentAmount;
        uint256 snapshot;
        uint256 startAt;
        uint256 endAt;
        uint256 spendingDeadline;
        uint256 donorCount;
        uint256 proposalCount;
        uint256 quorumPercent;
    }

    /* -------------------------------------------------------------------------- */
    /*                                   Events                                    */
    /* -------------------------------------------------------------------------- */

    /// @notice Emitted when a donation is made during the funding phase.
    event Donated(address indexed donor, uint256 amount);

    /// @notice Emitted when a donor withdraws funds (FAIL/BANNED).
    event Withdrawed(address indexed campaign, address indexed donor, uint256 amount);

    /// @notice Emitted on every campaign state transition.
    event CampaignStateChange(address indexed campaign, uint256 fundedAmount, CampaignState state);

    /// @notice Emitted when a new spending proposal is created.
    event NewProposalCreated(uint256 indexed id, uint256 startAt, uint256 endAt);

    /// @notice Emitted on every proposal state transition.
    event ProposalStateChange(uint256 indexed id, ProposalState state);

    /// @notice Emitted when an approved proposal is executed and funds transferred.
    event ProposalExecuted(uint256 indexed id, uint256 amount);

    /// @notice Emitted when the creator reclaims the upfront creator fee.
    event CreatorFeeRefunded(address indexed campaign, address creator, uint256 fee);

    /// @notice Emitted when a donor casts a vote on the active proposal.
    event Voted(uint256 indexed proposalId, address donor, bool isFor);

    /// @notice Emitted when the campaign is banned by the platform owner.
    event CampaignBanned(address campaign, address creator);

    /// @notice Scaffold: emitted if/when the platform collects a fee cut from a campaign.
    /// @dev Wired now so off-chain indexers can subscribe before the cut is enabled.
    event PlatformFeeCollected(address indexed campaign, address indexed collector, uint256 amount);

    /* -------------------------------------------------------------------------- */
    /*                                   Errors                                    */
    /* -------------------------------------------------------------------------- */

    /// @notice Caller is not allowed to perform this action.
    error Unauthorized();

    /// @notice Donation amount is below the 1 USDT minimum.
    error DonateAtLeastOneDollar();

    /// @notice The campaign creator may not donate to their own campaign (anti
    ///         self-funding / money-laundering guard).
    error CreatorCannotDonate();

    /// @notice Nothing left to withdraw for the caller.
    error NothingToWithdraw();

    /// @notice Function called while the campaign is in an incompatible state.
    error CannotExecuteInCurrentState();

    /// @notice Proposal withdraw amount is outside the campaign's allowed [min, max]% range
    ///         (the bounds are set per category + fund size at publish time).
    error WithdrawAmountOutOfRange();

    /// @notice The withdraw-policy percentages supplied at initialize are invalid
    ///         (e.g. zero min, or a bound above 100%).
    error InvalidWithdrawPolicy();

    /// @notice A VOTING or APPROVED proposal already exists.
    error CurrentProposalStillWorking();

    /// @notice The current proposal is not in the required state for this action.
    error NotInRightProposalState();

    /// @notice No proposal exists to act on.
    error NoProposalToVote();

    /// @notice Proposal end time must be at least 24h in the future.
    error ProposalEndTimeMustBe24hSince();

    /// @notice Donor has already voted on this proposal.
    error AlreadyVoted();

    /// @notice Proposal has already been executed.
    error ProposalAlreadyExecuted();

    /// @notice Proposal has not been approved.
    error ProposalNotApproved();

    /// @notice A zero address was supplied where a non-zero address is required.
    error InvalidAddress();

    /// @notice The proposal IPFS CID array must contain at least one entry.
    error EmptyProposalCID();

    /// @notice The campaign has reached its maximum number of proposals.
    error TooManyProposals();

    /* -------------------------------------------------------------------------- */
    /*                                  Functions                                  */
    /* -------------------------------------------------------------------------- */

    /// @notice Donate `_amount` of USDT to a campaign in the funding phase.
    /// @param _amount The donation amount (>= 1 USDT, i.e. 1e6).
    function donate(uint256 _amount) external;

    /// @notice Withdraw funds as a donor when the campaign FAILed or was BANNED.
    function withdraw() external;

    /// @notice Create a spending proposal (creator only, ACTIVE state).
    /// @param ipfsCID IPFS CID(s) describing the proposal.
    /// @param amount The USDT amount requested. Bounded to [minWithdrawPct, firstMax/maxWithdrawPct]%
    ///        of fundedAmount — the percentages are set per campaign category + fund size at publish.
    /// @param endAt The voting deadline (>= 24h from now).
    function createProposal(bytes[] calldata ipfsCID, uint256 amount, uint256 endAt) external;

    /// @notice Cast a vote on the current proposal, weighted by donation amount.
    /// @param isFor True for a supporting vote, false for an opposing vote.
    function castVote(bool isFor) external;

    /// @notice Execute the current APPROVED proposal, transferring funds to the creator.
    function executeProposal() external;

    /// @notice Reclaim the upfront creator fee when the campaign FAILed or COMPLETED.
    function withdrawCreatorFee() external;

    /// @notice Ban the campaign. Callable only by the platform factory.
    function banned() external;

    /// @notice Public state-sync trigger so off-chain callers can advance lifecycle.
    function syncState() external;

    /// @notice Voting power of the caller as a fraction of total funds (scaled by 1e6).
    function votingPower() external view returns (uint256);

    /// @notice Total amount donated by `donor`.
    function getDonation(address donor) external view returns (uint256);

    /// @notice Whether `donor` has contributed to this campaign.
    function isDonor(address donor) external view returns (bool);

    /// @notice The current (latest) proposal.
    function getCurrentProposal() external view returns (Proposal memory);

    /// @notice Aggregated read-only view of the full campaign state.
    function getCampaignInfo() external view returns (CampaignInfo memory);
}
