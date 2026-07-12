// SPDX-License-Identifier: MIT
pragma solidity ^0.8.20;

import "@openzeppelin/contracts/proxy/Clones.sol";
import "@openzeppelin/contracts/token/ERC20/utils/SafeERC20.sol";
import "@openzeppelin/contracts/interfaces/IERC20.sol";
import "@openzeppelin/contracts/access/Ownable2Step.sol";
import "@openzeppelin/contracts/utils/Pausable.sol";
import "./ICampaign.sol";
import "./Campaign.sol";

/// @title CrowdFundingPlatform
/// @notice Factory that deploys {Campaign} clones (EIP-1167) and governs them.
/// @dev Two-step ownership via {Ownable2Step}; emergency pause via {Pausable}.
///
/// OWNER PRIVILEGES (intentionally minimal, all documented):
///  - `pause` / `unpause`: halts NEW campaign creation only. Existing campaigns and all
///    donor/creator flows keep working — funds are never frozen by a pause.
///  - `banCampaign`: forces a campaign to BANNED, which returns funds to its
///    donors proportionally. The owner can never withdraw campaign funds to itself.
contract CrowdFundingPlatform is Ownable2Step, Pausable {
    using SafeERC20 for IERC20;
    using Clones for address;

    /* -------------------------------------------------------------------------- */
    /*                                    Types                                    */
    /* -------------------------------------------------------------------------- */

    /// @notice Charity categories. Ordinals MUST match the off-chain CampaignCategory enum
    ///         (Medical=0, Education=1, DisasterRelief=2, Infrastructure=3, Hardship=4).
    enum Category {
        Medical,
        Education,
        DisasterRelief,
        Infrastructure,
        Hardship
    }

    /// @notice Per-proposal withdraw bounds (percentages of fundedAmount) applied to a campaign,
    ///         chosen by (category, fund-size tier) at publish. `configured` distinguishes an owner
    ///         override from an unset slot (which falls back to the built-in default table).
    struct WithdrawPolicy {
        uint8 minPct;
        uint8 firstMaxPct;
        uint8 maxPct;
        bool configured;
    }

    /* -------------------------------------------------------------------------- */
    /*                                  Constants                                  */
    /* -------------------------------------------------------------------------- */

    /// @notice Contract version for upgrade/deployment tracking.
    string public constant VERSION = "1.0.0";

    /// @notice Creator deposit as a percentage of the funding target.
    uint256 private constant DEPOSIT_FEE = 5;

    /// @notice Minimum funding target: 100 USDT (6 decimals).
    uint256 private constant MIN_FUNDING_TARGET = 100e6;

    /// @notice Minimum campaign duration from now (24h).
    uint256 private constant MIN_DURATION = 86400;

    /// @notice Maximum campaign duration from now (90 days).
    uint256 private constant MAX_DURATION = 90 days;

    /// @notice Allowed approval-quorum bounds (percentage of fundedAmount).
    uint256 private constant MIN_QUORUM = 51;
    uint256 private constant MAX_QUORUM = 75;

    /// @notice Fund-size tier cut-offs (by funding target, 6-decimal USDT). Below SMALL_MAX is the
    ///         Small tier (0), below MEDIUM_MAX is Medium (1), otherwise Large (2). Larger funds get
    ///         smaller per-tranche ceilings (proportionate oversight — see the withdraw policy table).
    uint256 private constant TIER_SMALL_MAX = 10_000e6;
    uint256 private constant TIER_MEDIUM_MAX = 100_000e6;

    /// @notice Number of charity categories (must match Campaign category enum ordinals used off-chain).
    uint8 private constant CATEGORY_COUNT = 5;
    /// @notice Number of fund-size tiers.
    uint8 private constant TIER_COUNT = 3;

    /* -------------------------------------------------------------------------- */
    /*                               State variables                              */
    /* -------------------------------------------------------------------------- */

    /// @notice The USDT token used across all campaigns.
    IERC20 public immutable usdt;

    /// @notice The Campaign implementation that clones delegate to.
    address public immutable campaignImplementation;

    /// @notice Approval quorum (percent of fundedAmount) applied to every campaign.
    uint256 public immutable quorumPercent;

    /// @notice All deployed campaign clones, in creation order.
    Campaign[] public campaignList;

    /// @notice O(1) registry of campaigns deployed by this factory.
    mapping(address => bool) public isCampaign;

    /// @notice Owner overrides of the withdraw policy, keyed by (category * TIER_COUNT + tier).
    ///         An unset (or non-`configured`) slot falls back to {_defaultPolicy}.
    mapping(uint256 => WithdrawPolicy) private withdrawPolicyOverride;

    /* -------------------------------------------------------------------------- */
    /*                                   Events                                    */
    /* -------------------------------------------------------------------------- */

    /// @notice Emitted when a new campaign clone is published. `category` is the creator-declared
    ///         charity category (off-chain indexer cross-checks it against the admin-approved value).
    event CampaignPublished(address indexed campaign, address indexed creator, uint256 fundingTarget, uint8 category);

    /// @notice Emitted when the owner overrides the withdraw policy for a (category, tier) cell.
    event WithdrawPolicySet(uint8 indexed category, uint8 indexed tier, uint8 minPct, uint8 firstMaxPct, uint8 maxPct);

    /// @notice Emitted when the platform owner bans a campaign.
    event CampaignBannedByPlatform(address indexed campaign, address indexed owner);

    /* -------------------------------------------------------------------------- */
    /*                                   Errors                                    */
    /* -------------------------------------------------------------------------- */

    error InvalidFundingTarget();
    error InvalidEndTime();
    error CampaignNotFound();
    error InvalidAddress();
    error InvalidQuorum();
    error InvalidCategory();
    error InvalidPolicy();

    /* -------------------------------------------------------------------------- */
    /*                                  Modifiers                                  */
    /* -------------------------------------------------------------------------- */

    /// @dev Reverts if `campaign` was not deployed by this factory.
    modifier campaignExists(address campaign) {
        if (!isCampaign[campaign]) revert CampaignNotFound();
        _;
    }

    /* -------------------------------------------------------------------------- */
    /*                                 Constructor                                 */
    /* -------------------------------------------------------------------------- */

    /// @notice Deploys the platform and the campaign implementation.
    /// @param _usdt The USDT token address (must be non-zero).
    /// @param _quorumPercent Approval quorum for all campaigns (51-75). Use 60 as default.
    constructor(address _usdt, uint256 _quorumPercent) Ownable(msg.sender) {
        if (_usdt == address(0)) revert InvalidAddress();
        if (_quorumPercent < MIN_QUORUM || _quorumPercent > MAX_QUORUM) revert InvalidQuorum();
        usdt = IERC20(_usdt);
        quorumPercent = _quorumPercent;
        campaignImplementation = address(new Campaign());
    }

    /* -------------------------------------------------------------------------- */
    /*                                   Writes                                    */
    /* -------------------------------------------------------------------------- */

    /// @notice Publish a new campaign clone and deposit the 5% creator fee.
    /// @dev Clone, fee transfer and initialize happen atomically — no front-run window. The per-proposal
    ///      withdraw bounds are resolved from the (category, fund-size tier) policy and locked into the
    ///      clone here, so a campaign's disbursement rules are fixed and visible from publish.
    /// @param _fundingTarget The funding goal (>= 100 USDT).
    /// @param _endAt The funding deadline (between 24h and 90 days from now).
    /// @param _category The charity category (0-4); selects the withdraw policy together with fund size.
    /// @return clone The address of the newly deployed campaign clone.
    function publishCampaign(uint256 _fundingTarget, uint256 _endAt, uint8 _category)
        external
        whenNotPaused
        returns (address clone)
    {
        if (_fundingTarget < MIN_FUNDING_TARGET) revert InvalidFundingTarget();
        if (_endAt < block.timestamp + MIN_DURATION || _endAt > block.timestamp + MAX_DURATION)
            revert InvalidEndTime();
        if (_category >= CATEGORY_COUNT) revert InvalidCategory();

        // Resolve the withdraw bounds for this campaign's category + fund-size tier.
        (uint8 minPct, uint8 firstMaxPct, uint8 maxPct) = _resolvePolicy(_category, _tierFor(_fundingTarget));

        clone = campaignImplementation.clone();

        uint256 depositFee = (_fundingTarget * DEPOSIT_FEE) / 100;

        // Pull the creator fee directly into the clone before initialization.
        usdt.safeTransferFrom(msg.sender, clone, depositFee);

        Campaign(clone).initialize(
            address(usdt),
            msg.sender,
            depositFee,
            _fundingTarget,
            _endAt,
            quorumPercent,
            minPct,
            firstMaxPct,
            maxPct
        );

        campaignList.push(Campaign(clone));
        isCampaign[clone] = true;

        emit CampaignPublished(clone, msg.sender, _fundingTarget, _category);
    }

    /* -------------------------------------------------------------------------- */
    /*                              Withdraw policy                                */
    /* -------------------------------------------------------------------------- */

    /// @notice Override the withdraw policy for one (category, tier) cell. Owner only.
    /// @dev Applies only to campaigns published AFTER this call — existing clones keep the bounds
    ///      they locked at publish. Percentages must satisfy 0 < min <= first,max <= 100.
    function setWithdrawPolicy(uint8 category, uint8 tier, uint8 minPct, uint8 firstMaxPct, uint8 maxPct)
        external
        onlyOwner
    {
        if (category >= CATEGORY_COUNT || tier >= TIER_COUNT) revert InvalidCategory();
        if (minPct == 0 || minPct > firstMaxPct || minPct > maxPct || firstMaxPct > 100 || maxPct > 100)
            revert InvalidPolicy();

        withdrawPolicyOverride[uint256(category) * TIER_COUNT + tier] =
            WithdrawPolicy(minPct, firstMaxPct, maxPct, true);
        emit WithdrawPolicySet(category, tier, minPct, firstMaxPct, maxPct);
    }

    /// @notice The effective withdraw policy for a (category, tier): an owner override if set,
    ///         otherwise the built-in default. Lets the backend/frontend mirror the on-chain rule.
    function getWithdrawPolicy(uint8 category, uint8 tier)
        external
        view
        returns (uint8 minPct, uint8 firstMaxPct, uint8 maxPct)
    {
        if (category >= CATEGORY_COUNT || tier >= TIER_COUNT) revert InvalidCategory();
        return _resolvePolicy(category, tier);
    }

    /// @notice The fund-size tier (0 Small / 1 Medium / 2 Large) for a funding target.
    function tierFor(uint256 fundingTarget) external pure returns (uint8) {
        return _tierFor(fundingTarget);
    }

    /// @notice Ban a campaign (returns its funds to donors). Owner only.
    /// @param campaignId The clone address to ban.
    function banCampaign(address campaignId) external onlyOwner campaignExists(campaignId) {
        ICampaign(campaignId).banned();
        emit CampaignBannedByPlatform(campaignId, msg.sender);
    }

    /// @notice Pause new campaign creation (emergency). Owner only.
    function pause() external onlyOwner {
        _pause();
    }

    /// @notice Resume new campaign creation. Owner only.
    function unpause() external onlyOwner {
        _unpause();
    }

    /* -------------------------------------------------------------------------- */
    /*                                    Reads                                    */
    /* -------------------------------------------------------------------------- */

    /// @notice Total number of published campaigns.
    function getCampaignCount() external view returns (uint256) {
        return campaignList.length;
    }

    /* -------------------------------------------------------------------------- */
    /*                         Withdraw policy (internal)                          */
    /* -------------------------------------------------------------------------- */

    function _tierFor(uint256 fundingTarget) internal pure returns (uint8) {
        if (fundingTarget < TIER_SMALL_MAX) return 0;   // Small
        if (fundingTarget < TIER_MEDIUM_MAX) return 1;  // Medium
        return 2;                                       // Large
    }

    /// @dev Owner override if configured, else the built-in default table.
    function _resolvePolicy(uint8 category, uint8 tier)
        internal
        view
        returns (uint8 minPct, uint8 firstMaxPct, uint8 maxPct)
    {
        WithdrawPolicy memory o = withdrawPolicyOverride[uint256(category) * TIER_COUNT + tier];
        if (o.configured) return (o.minPct, o.firstMaxPct, o.maxPct);
        return _defaultPolicy(category, tier);
    }

    /// @dev Built-in disbursement policy matrix. `minPct` is per size tier (anti-dust); `firstMaxPct` /
    ///      `maxPct` are per (category, tier). Urgent categories front-load (first > subsequent);
    ///      infrastructure/education back-load; every category shrinks as the fund grows.
    ///      Tiers: 0 Small (<10k) · 1 Medium (<100k) · 2 Large (>=100k).
    function _defaultPolicy(uint8 category, uint8 tier)
        internal
        pure
        returns (uint8 minPct, uint8 firstMaxPct, uint8 maxPct)
    {
        minPct = tier == 0 ? 5 : (tier == 1 ? 3 : 2);

        if (category == uint8(Category.Medical)) {
            if (tier == 0) { firstMaxPct = 40; maxPct = 35; }
            else if (tier == 1) { firstMaxPct = 30; maxPct = 25; }
            else { firstMaxPct = 20; maxPct = 20; }
        } else if (category == uint8(Category.Education)) {
            if (tier == 0) { firstMaxPct = 25; maxPct = 30; }
            else if (tier == 1) { firstMaxPct = 20; maxPct = 25; }
            else { firstMaxPct = 15; maxPct = 20; }
        } else if (category == uint8(Category.DisasterRelief)) {
            if (tier == 0) { firstMaxPct = 50; maxPct = 40; }
            else if (tier == 1) { firstMaxPct = 35; maxPct = 30; }
            else { firstMaxPct = 25; maxPct = 20; }
        } else if (category == uint8(Category.Infrastructure)) {
            if (tier == 0) { firstMaxPct = 15; maxPct = 25; }
            else if (tier == 1) { firstMaxPct = 12; maxPct = 20; }
            else { firstMaxPct = 10; maxPct = 15; }
        } else { // Hardship
            if (tier == 0) { firstMaxPct = 30; maxPct = 30; }
            else if (tier == 1) { firstMaxPct = 25; maxPct = 25; }
            else { firstMaxPct = 20; maxPct = 15; }
        }
    }

    /// @notice Paginated list of campaign clones.
    /// @param offset Starting index.
    /// @param limit Maximum number of items to return.
    /// @return page The slice of campaigns in [offset, offset+limit).
    function getCampaigns(uint256 offset, uint256 limit)
        external
        view
        returns (Campaign[] memory page)
    {
        uint256 total = campaignList.length;
        if (offset >= total || limit == 0) {
            return new Campaign[](0);
        }

        uint256 end = offset + limit;
        if (end > total) {
            end = total;
        }

        page = new Campaign[](end - offset);
        for (uint256 i = offset; i < end; i++) {
            page[i - offset] = campaignList[i];
        }
    }
}
