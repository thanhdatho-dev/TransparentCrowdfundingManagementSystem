// SPDX-License-Identifier: MIT
pragma solidity ^0.8.20;

import "./ICampaign.sol";
import "@openzeppelin/contracts/token/ERC20/utils/SafeERC20.sol";
import "@openzeppelin/contracts/interfaces/IERC20.sol";
import "@openzeppelin/contracts/utils/ReentrancyGuard.sol";
import "@openzeppelin/contracts/proxy/utils/Initializable.sol";

/// @title Campaign
/// @notice A single crowdfunding campaign deployed as an EIP-1167 minimal proxy.
/// @dev Implements {ICampaign}. The implementation contract itself is disabled in
///      its constructor via {_disableInitializers} so it can never be used directly.
///
/// Design notes:
///  - Reentrancy: every token-moving function is `nonReentrant`, placed first in the
///    modifier list so re-entry is rejected at the guard before any other check, and
///    all logic follows checks-effects-interactions.
///  - Overflow: Solidity 0.8 checked math; all manual math is share/percentage based
///    and bounded (numerators <= balances, denominators are non-zero in their states).
///  - State machine: FUNDING -> {ACTIVE, FAIL}; ACTIVE -> {COMPLETED, BANNED}.
///    FAIL/BANNED/COMPLETED are terminal with explicit withdrawal exits.
///  - No permanent locks: FAIL/BANNED/EXPIRED refund donors; COMPLETED refunds the
///    creator fee. An ACTIVE campaign whose creator goes idle cannot trap funds: after
///    SPENDING_PERIOD it auto-transitions to EXPIRED (trustlessly, via syncState or any
///    state-touching call) and donors reclaim the remaining balance pro-rata WITHOUT
///    needing the platform owner. The owner's `banCampaign` remains an earlier,
///    optional safety valve; it is no longer a dependency for fund recovery.
///  - Voting integrity: donations are frozen the instant the campaign turns ACTIVE
///    (`donate` reverts outside FUNDING), so live `donations[]` reads during voting are
///    equivalent to a snapshot — there is no late-donation vote-manipulation vector and
///    no flash-loan vector (funds cannot exit ACTIVE).
///  - Gas: no user-facing unbounded loops; proposal growth is capped by MAX_PROPOSALS.
contract Campaign is ICampaign, ReentrancyGuard, Initializable {
    using SafeERC20 for IERC20;

    /* -------------------------------------------------------------------------- */
    /*                                  Constants                                  */
    /* -------------------------------------------------------------------------- */

    /// @notice Contract version for upgrade/deployment tracking.
    string public constant VERSION = "1.0.0";

    /// @notice Fixed-point scale used for percentage / share math.
    uint256 private constant SCALE_FACTOR = 1e6;

    /// @notice Minimum donation: 1 USDT (6 decimals).
    uint256 private constant MIN_DONATION = 1e6;

    /// @notice Minimum voting window for a proposal (24h, in seconds).
    uint256 private constant MIN_PROPOSAL_ENDTIME = 86400;

    /// @notice Time an ACTIVE campaign has to complete before donors may reclaim funds.
    /// @dev After this window the campaign auto-transitions to EXPIRED, giving donors a
    ///      trustless exit if the creator abandons spending. The creator forfeits their
    ///      fee deposit on expiry (it is distributed to donors), aligning incentives to
    ///      either finish or never start.
    uint256 private constant SPENDING_PERIOD = 365 days;

    /// @notice Hard cap on proposals per campaign to bound storage growth.
    /// @dev COMPLETED is reachable in ~6 max-size proposals; 50 is ample headroom.
    uint256 private constant MAX_PROPOSALS = 50;

    /* -------------------------------------------------------------------------- */
    /*                               State variables                              */
    /* -------------------------------------------------------------------------- */

    address public factory;
    address public creator;
    CampaignState public state;
    uint256 public creatorFee;
    uint256 public fundingTarget;

    /// @notice Total donations received (excludes the creator fee deposit).
    uint256 public fundedAmount;

    /// @notice Total donations spent through executed proposals.
    uint256 public spentAmount;

    /// @notice Balance snapshot taken at ACTIVE/BANNED/execution time.
    uint256 public snapshot;
    uint256 public startAt;
    uint256 public endAt;

    /// @notice Deadline by which an ACTIVE campaign must complete; after this donors
    ///         may reclaim remaining funds. Set to 0 until the campaign turns ACTIVE.
    uint256 public spendingDeadline;

    /// @notice Number of unique donors.
    uint256 public donorCount;

    /// @notice "For" votes (as a % of fundedAmount) required to approve a proposal.
    uint256 public quorumPercent;

    /// @notice Per-proposal withdraw bounds as percentages of fundedAmount, set once at
    ///         initialize from the platform's category + fund-size policy table. Immutable
    ///         for the life of the campaign (locked at publish; donors know the rules upfront).
    ///  - minWithdrawPct: floor per tranche (anti-dust).
    ///  - firstMaxWithdrawPct: ceiling until the FIRST successful disbursement (usually tighter).
    ///  - maxWithdrawPct: ceiling for every proposal after the first disbursement.
    uint8 public minWithdrawPct;
    uint8 public firstMaxWithdrawPct;
    uint8 public maxWithdrawPct;

    IERC20 public usdt;

    DonatingRecord[] private donatingRecord;
    mapping(address => uint256) private donations;
    mapping(address => bool) private donors;

    Proposal[] private proposals;
    mapping(address => mapping(uint256 => bool)) private votes;

    /* -------------------------------------------------------------------------- */
    /*                                 Constructor                                 */
    /* -------------------------------------------------------------------------- */

    /// @notice Disables initializers on the implementation so it cannot be used directly.
    constructor() {
        _disableInitializers();
    }

    /// @notice Initialize a freshly-cloned campaign. Callable once, by the factory.
    /// @dev Initialization is performed atomically inside the factory's
    ///      `publishCampaign` (clone + fund + initialize in a single tx), so there is
    ///      no front-running window between deployment and initialization.
    /// @param _usdt The USDT token address.
    /// @param _creator The campaign creator.
    /// @param _creatorFee The upfront creator fee deposited into this clone.
    /// @param _fundingTarget The funding goal.
    /// @param _endAt The funding deadline.
    /// @param _quorumPercent Approval threshold as a percentage of fundedAmount.
    /// @param _minWithdrawPct Per-tranche withdraw floor (% of fundedAmount).
    /// @param _firstMaxWithdrawPct Withdraw ceiling for the first proposal (% of fundedAmount).
    /// @param _maxWithdrawPct Withdraw ceiling for subsequent proposals (% of fundedAmount).
    function initialize(
        address _usdt,
        address _creator,
        uint256 _creatorFee,
        uint256 _fundingTarget,
        uint256 _endAt,
        uint256 _quorumPercent,
        uint8 _minWithdrawPct,
        uint8 _firstMaxWithdrawPct,
        uint8 _maxWithdrawPct
    ) external initializer {
        if (_usdt == address(0) || _creator == address(0)) revert InvalidAddress();
        // Defence-in-depth: the factory resolves these from a validated policy, but reject a
        // nonsensical set outright (zero floor, floor above a ceiling, or any bound over 100%).
        if (
            _minWithdrawPct == 0 ||
            _minWithdrawPct > _firstMaxWithdrawPct ||
            _minWithdrawPct > _maxWithdrawPct ||
            _firstMaxWithdrawPct > 100 ||
            _maxWithdrawPct > 100
        ) revert InvalidWithdrawPolicy();

        factory = msg.sender;
        creator = _creator;
        creatorFee = _creatorFee;
        state = CampaignState.FUNDING;
        fundingTarget = _fundingTarget;
        startAt = block.timestamp;
        endAt = _endAt;
        quorumPercent = _quorumPercent;
        minWithdrawPct = _minWithdrawPct;
        firstMaxWithdrawPct = _firstMaxWithdrawPct;
        maxWithdrawPct = _maxWithdrawPct;
        usdt = IERC20(_usdt);
    }

    /* -------------------------------------------------------------------------- */
    /*                                  Modifiers                                  */
    /* -------------------------------------------------------------------------- */

    /// @dev Syncs the campaign lifecycle before running the body.
    modifier synced() {
        _syncState();
        _;
    }

    modifier onlyCampaignState(CampaignState _state) {
        if (state != _state) revert CannotExecuteInCurrentState();
        _;
    }

    modifier onlyCreator() {
        if (msg.sender != creator) revert Unauthorized();
        _;
    }

    modifier onlyDonor() {
        if (!donors[msg.sender]) revert Unauthorized();
        _;
    }

    modifier onlyFactory() {
        if (msg.sender != factory) revert Unauthorized();
        _;
    }

    /// @dev Donors may withdraw in any terminal "refund" state.
    modifier onlyRefundable() {
        if (
            state != CampaignState.BANNED &&
            state != CampaignState.FAIL &&
            state != CampaignState.EXPIRED
        ) revert CannotExecuteInCurrentState();
        _;
    }

    /* -------------------------------------------------------------------------- */
    /*                                   Writes                                    */
    /* -------------------------------------------------------------------------- */

    /// @inheritdoc ICampaign
    function donate(uint256 _amount) external nonReentrant synced {
        if (state != CampaignState.FUNDING) revert CannotExecuteInCurrentState();
        // The creator cannot fund their own campaign: self-donations would let a creator
        // inflate funded totals, manufacture donor-vote weight, and round-trip their own
        // money through the contract (a money-laundering vector). Reject up front.
        if (msg.sender == creator) revert CreatorCannotDonate();
        if (_amount < MIN_DONATION) revert DonateAtLeastOneDollar();

        usdt.safeTransferFrom(msg.sender, address(this), _amount);

        donatingRecord.push(DonatingRecord(msg.sender, _amount, block.timestamp));
        donations[msg.sender] += _amount;
        if (!donors[msg.sender]) {
            donors[msg.sender] = true;
            donorCount += 1;
        }
        fundedAmount += _amount;

        emit Donated(msg.sender, _amount);

        // Auto-transition to ACTIVE once the target is reached. From here donations
        // are frozen, which is what makes live vote weights equivalent to a snapshot.
        if (fundedAmount >= fundingTarget) {
            _activate();
        }
    }

    /// @inheritdoc ICampaign
    function withdraw() external nonReentrant synced onlyRefundable onlyDonor {
        uint256 owed = donations[msg.sender];
        if (owed == 0) revert NothingToWithdraw();

        uint256 withdrawable;
        if (state == CampaignState.FAIL) {
            // FAIL: donor reclaims the full donation.
            withdrawable = owed;
        } else {
            // BANNED / EXPIRED: proportional share of the snapshot balance. Single
            // division keeps rounding error minimal (sub-wei dust at most).
            withdrawable = (snapshot * owed) / fundedAmount;
        }

        donations[msg.sender] = 0; // Effects before interaction.
        usdt.safeTransfer(msg.sender, withdrawable);
        emit Withdrawed(address(this), msg.sender, withdrawable);
    }

    /// @inheritdoc ICampaign
    function createProposal(
        bytes[] calldata ipfsCID,
        uint256 amount,
        uint256 _endAt
    ) external synced onlyCampaignState(CampaignState.ACTIVE) onlyCreator {
        if (ipfsCID.length == 0) revert EmptyProposalCID();
        if (proposals.length >= MAX_PROPOSALS) revert TooManyProposals();

        // Block creation while a proposal is still VOTING or APPROVED-but-unexecuted.
        if (proposals.length != 0) {
            Proposal storage last = proposals[proposals.length - 1];
            _syncProposalState(last);
            if (last.state == ProposalState.VOTING || last.state == ProposalState.APPROVED)
                revert CurrentProposalStillWorking();
        }

        // The tighter first-tranche cap (firstMaxWithdrawPct) applies until the first SUCCESSFUL
        // disbursement — gated on spentAmount, not proposals.length, so a proposal that failed (and
        // therefore disbursed nothing) does not consume the first-proposal allowance. Once anything has
        // been spent, subsequent proposals use maxWithdrawPct. Percentages set per category + fund size.
        uint256 maxProposalWithdraw = (spentAmount == 0)
            ? _maxProposalWithdraw(firstMaxWithdrawPct)
            : _maxProposalWithdraw(maxWithdrawPct);
        uint256 minProposalWithdraw = _minProposalWithdraw();

        if (amount < minProposalWithdraw || amount > maxProposalWithdraw)
            revert WithdrawAmountOutOfRange();

        // Voting window must be at least 24h.
        if (_endAt <= block.timestamp + MIN_PROPOSAL_ENDTIME)
            revert ProposalEndTimeMustBe24hSince();

        uint256 id = proposals.length;
        proposals.push(
            Proposal(id, amount, 0, 0, block.timestamp, _endAt, ipfsCID, ProposalState.VOTING)
        );

        emit NewProposalCreated(id, block.timestamp, _endAt);
    }

    /// @inheritdoc ICampaign
    /// @dev Vote weight is the caller's current `donations` balance. This is safe and
    ///      equivalent to a creation-time snapshot because donations are immutable once
    ///      the campaign is ACTIVE (see {donate}).
    function castVote(bool isFor) external synced onlyCampaignState(CampaignState.ACTIVE) onlyDonor {
        if (proposals.length == 0) revert NoProposalToVote();

        Proposal storage proposal = proposals[proposals.length - 1];
        _syncProposalState(proposal);

        if (proposal.state != ProposalState.VOTING) revert NotInRightProposalState();
        if (votes[msg.sender][proposal.id]) revert AlreadyVoted();

        votes[msg.sender][proposal.id] = true;
        if (isFor) {
            proposal.forVotes += donations[msg.sender];
        } else {
            proposal.againstVotes += donations[msg.sender];
        }
        emit Voted(proposal.id, msg.sender, isFor);
    }

    /// @inheritdoc ICampaign
    function executeProposal()
        external
        nonReentrant
        synced
        onlyCreator
        onlyCampaignState(CampaignState.ACTIVE)
    {
        if (proposals.length == 0) revert NoProposalToVote();

        Proposal storage proposal = proposals[proposals.length - 1];
        _syncProposalState(proposal);

        if (proposal.state == ProposalState.EXECUTED) revert ProposalAlreadyExecuted();
        if (proposal.state != ProposalState.APPROVED) revert ProposalNotApproved();

        proposal.state = ProposalState.EXECUTED;
        emit ProposalStateChange(proposal.id, proposal.state);

        // Effects before interaction.
        uint256 amount = proposal.amount;
        spentAmount += amount;

        usdt.safeTransfer(creator, amount);
        snapshot = usdt.balanceOf(address(this));

        emit ProposalExecuted(proposal.id, amount);

        // COMPLETED once all donated funds have been spent. fundedAmount tracks only
        // donations (the creator fee is held separately), so this comparison is exact.
        if (spentAmount >= fundedAmount) {
            state = CampaignState.COMPLETED;
            emit CampaignStateChange(address(this), fundedAmount, state);
        }
    }

    /// @inheritdoc ICampaign
    function withdrawCreatorFee() external nonReentrant synced onlyCreator {
        if (state != CampaignState.FAIL && state != CampaignState.COMPLETED)
            revert CannotExecuteInCurrentState();
        if (creatorFee == 0) revert NothingToWithdraw();

        uint256 fee = creatorFee;
        creatorFee = 0; // Effects before interaction.
        usdt.safeTransfer(creator, fee);

        emit CreatorFeeRefunded(address(this), creator, fee);
    }

    /// @inheritdoc ICampaign
    /// @dev Owner safety valve. Distributes the snapshot balance proportionally to
    ///      donors via {withdraw}; the owner never receives campaign funds.
    ///
    ///      Fee-deposit handling depends on the lifecycle stage at ban time:
    ///        - FUNDING (campaign never activated): the creator's fee deposit is RETURNED to the
    ///          creator and excluded from the snapshot, so donors reclaim exactly their donations
    ///          and nothing more. Otherwise a banned funding campaign would refund each donor their
    ///          donation PLUS a pro-rata slice of the deposit — a guaranteed profit that turns
    ///          reporting into a "report-to-earn" lever (donate, spam reports to force a ban, profit).
    ///        - ACTIVE: the deposit is forfeited to donors (folded into the snapshot) as a misconduct
    ///          penalty against a creator who already gained access to spending.
    function banned() external nonReentrant onlyFactory {
        if (
            state == CampaignState.BANNED ||
            state == CampaignState.COMPLETED ||
            state == CampaignState.EXPIRED
        ) revert CannotExecuteInCurrentState();

        if (state == CampaignState.FUNDING && creatorFee > 0) {
            uint256 fee = creatorFee;
            creatorFee = 0; // Effects before interaction.
            usdt.safeTransfer(creator, fee);
            emit CreatorFeeRefunded(address(this), creator, fee);
        }

        snapshot = usdt.balanceOf(address(this));
        state = CampaignState.BANNED;
        emit CampaignBanned(address(this), creator);
        emit CampaignStateChange(address(this), fundedAmount, state);
    }

    /// @inheritdoc ICampaign
    function syncState() external {
        _syncState();
    }

    /* -------------------------------------------------------------------------- */
    /*                               Internal logic                               */
    /* -------------------------------------------------------------------------- */

    /// @dev Lazy state machine driver:
    ///      - FUNDING -> ACTIVE / FAIL once the funding deadline passes. The ACTIVE
    ///        branch is a defensive fallback: in normal flow {donate} auto-activates the
    ///        moment the target is met, so FUNDING never persists once funded.
    ///      - ACTIVE -> EXPIRED once the spending deadline passes, giving donors a
    ///        trustless reclaim path if the creator abandons the campaign.
    function _syncState() internal {
        if (state == CampaignState.FUNDING && block.timestamp >= endAt) {
            if (fundedAmount >= fundingTarget) {
                _activate();
            } else {
                state = CampaignState.FAIL;
                emit CampaignStateChange(address(this), fundedAmount, state);
            }
        } else if (state == CampaignState.ACTIVE && block.timestamp >= spendingDeadline) {
            snapshot = usdt.balanceOf(address(this));
            state = CampaignState.EXPIRED;
            emit CampaignStateChange(address(this), fundedAmount, state);
        }
    }

    /// @dev Enters the ACTIVE state: freezes donations, snapshots the balance and starts
    ///      the spending clock. Used by both the donate auto-transition and the deadline
    ///      sync so the two paths can never diverge.
    function _activate() internal {
        state = CampaignState.ACTIVE;
        snapshot = usdt.balanceOf(address(this));
        spendingDeadline = block.timestamp + SPENDING_PERIOD;
        emit CampaignStateChange(address(this), fundedAmount, state);
    }

    /// @dev Resolves a VOTING proposal to APPROVED/FAIL. Besides the normal post-deadline
    ///      resolution, it also resolves EARLY — before `endAt` — whenever the outcome is already
    ///      locked, since votes are immutable (one per donor, never withdrawn):
    ///        - APPROVE is locked the instant `forVotes` reaches the threshold: `forVotes` only ever
    ///          grows, so it can never fall back below it.
    ///        - FAIL is locked once a pass becomes unreachable: even if every remaining (unvoted)
    ///          donor voted FOR, the most `forVotes` could reach is `fundedAmount - againstVotes`
    ///          (donors who already voted AGAINST have spent their vote), so if that is still below
    ///          the threshold the proposal can never pass.
    function _syncProposalState(Proposal storage proposal) internal {
        if (proposal.state != ProposalState.VOTING) return;

        uint256 required = _forVotesRequired();
        bool approveLocked = proposal.forVotes >= required;
        bool failLocked = fundedAmount - proposal.againstVotes < required;

        if (block.timestamp >= proposal.endAt || approveLocked || failLocked) {
            proposal.state = approveLocked ? ProposalState.APPROVED : ProposalState.FAIL;
            emit ProposalStateChange(proposal.id, proposal.state);
        }
    }

    /* -------------------------------------------------------------------------- */
    /*                                    Reads                                    */
    /* -------------------------------------------------------------------------- */

    /// @notice All raw donation records (duplicates per donor allowed).
    function getDonations() external view returns (DonatingRecord[] memory) {
        return donatingRecord;
    }

    /// @notice All proposals.
    function getProposals() external view returns (Proposal[] memory) {
        return proposals;
    }

    /// @inheritdoc ICampaign
    function getDonation(address donor) external view returns (uint256) {
        return donations[donor];
    }

    /// @inheritdoc ICampaign
    function isDonor(address donor) external view returns (bool) {
        return donors[donor];
    }

    /// @inheritdoc ICampaign
    function getCurrentProposal() external view returns (Proposal memory) {
        if (proposals.length == 0) revert NoProposalToVote();
        return proposals[proposals.length - 1];
    }

    /// @inheritdoc ICampaign
    function getCampaignInfo() external view returns (CampaignInfo memory) {
        return
            CampaignInfo({
                factory: factory,
                creator: creator,
                state: state,
                creatorFee: creatorFee,
                fundingTarget: fundingTarget,
                fundedAmount: fundedAmount,
                spentAmount: spentAmount,
                snapshot: snapshot,
                startAt: startAt,
                endAt: endAt,
                spendingDeadline: spendingDeadline,
                donorCount: donorCount,
                proposalCount: proposals.length,
                quorumPercent: quorumPercent
            });
    }

    /// @inheritdoc ICampaign
    function votingPower()
        external
        view
        onlyCampaignState(CampaignState.ACTIVE)
        returns (uint256)
    {
        return _calcDonationPercentage();
    }

    /* -------------------------------------------------------------------------- */
    /*                                   Private                                   */
    /* -------------------------------------------------------------------------- */

    function _calcDonationPercentage() private view returns (uint256) {
        return (donations[msg.sender] * SCALE_FACTOR) / fundedAmount;
    }

    function _forVotesRequired() private view returns (uint256) {
        return (fundedAmount * quorumPercent) / 100;
    }

    function _minProposalWithdraw() private view returns (uint256) {
        return (fundedAmount * minWithdrawPct) / 100;
    }

    function _maxProposalWithdraw(uint8 threshold) private view returns (uint256) {
        return (fundedAmount * threshold) / 100;
    }
}
