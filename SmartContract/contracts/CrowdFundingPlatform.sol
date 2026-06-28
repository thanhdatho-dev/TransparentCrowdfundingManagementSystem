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

    /* -------------------------------------------------------------------------- */
    /*                                   Events                                    */
    /* -------------------------------------------------------------------------- */

    /// @notice Emitted when a new campaign clone is published.
    event CampaignPublished(address indexed campaign, address indexed creator, uint256 fundingTarget);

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
    /// @dev Clone, fee transfer and initialize happen atomically — no front-run window.
    /// @param _fundingTarget The funding goal (>= 100 USDT).
    /// @param _endAt The funding deadline (between 24h and 90 days from now).
    /// @return clone The address of the newly deployed campaign clone.
    function publishCampaign(uint256 _fundingTarget, uint256 _endAt)
        external
        whenNotPaused
        returns (address clone)
    {
        if (_fundingTarget < MIN_FUNDING_TARGET) revert InvalidFundingTarget();
        if (_endAt < block.timestamp + MIN_DURATION || _endAt > block.timestamp + MAX_DURATION)
            revert InvalidEndTime();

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
            quorumPercent
        );

        campaignList.push(Campaign(clone));
        isCampaign[clone] = true;

        emit CampaignPublished(clone, msg.sender, _fundingTarget);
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
